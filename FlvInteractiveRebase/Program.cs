using CommandLine;
using CommandLine.Text;
using FlvInteractiveRebase.Amf;
using FlvInteractiveRebase.Fib;
using FlvInteractiveRebase.Flv;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace FlvInteractiveRebase
{
    internal static class Program
    {
        internal static bool Quite { get; private set; } = false;

        private static int Main(string[] args)
        {
            try
            {
                SentenceBuilder.Factory = () => FibSentenceBuilder.Singleton;
                return Parser.Default.ParseArguments<LaunchOptions.About, LaunchOptions.Parse, LaunchOptions.Build, LaunchOptions.Extract>(args)
                    .MapResult(
                    (LaunchOptions.About opts) => RunAboutAndReturnExitCode(opts),
                    (LaunchOptions.Parse opts) => RunParseAndReturnExitCode(opts),
                    (LaunchOptions.Build opts) => RunBuildAndReturnExitCode(opts),
                    (LaunchOptions.Extract opts) => RunExtractAndReturnExitCode(opts),
                    errs => 1);
            }
            catch (FlvException flv)
            {
                if (!Quite)
                    Console.WriteLine($"Error reading or writing the FLV file: {flv.Message}\n{flv.StackTrace}");
                return 1;
            }
            catch (FibException fib)
            {
                if (!Quite)
                    Console.WriteLine("Error parsing the fib file: " + fib.Message);
                return 1;
            }
            catch (Exception e)
            {
                if (!Quite)
                    Console.WriteLine("Runtime error:\n" + e.ToString());
                return 1;
            }
        }

        private static int RunAboutAndReturnExitCode(LaunchOptions.About opts)
        {
            Console.WriteLine(@"FLV file editing tool fib (FlvInteractiveRebase) internal beta 1
    By genteure ( fib-beta@danmuji.org )

This software is a command-line tool and is not meant to be run by double-clicking.

Core features:
  - Edit FLV files at the Tag level to resolve various unusual problems
  - Use a simple text file as the command format for easy manual editing
  - The text format also makes it easy to write scripts and automate processing
  - Command files are small and easy to share, helping users who are less familiar with FLV details repair files

Main usage:
Note: assumes that the executable is named fib

1. Read an FLV file and generate a command file
  ./fib parse broken.flv command.xml

2. Read another FLV file for reference or copying data
  ./fib parse reference.flv reference-command.xml

3. Edit the command text file manually

4. Generate a new FLV file using the modified command file
  ./fib build command.xml repaired.flv

For help, run
  ./fib help
");

            if (!opts.SkipReadLine)
            {
                Console.WriteLine("Press Enter to close...");
                Console.ReadLine();
            }

            return 0;
        }

        private static int RunParseAndReturnExitCode(LaunchOptions.Parse opts)
        {
            Quite = opts.Quite;

            var input = new FileInfo(opts.InputPath);
            if (!input.Exists)
            {
                if (!Quite)
                    Console.WriteLine("The FLV file does not exist");
                return 1;
            }

            var fib = new FileInfo(opts.FibPath);
            if (fib.Exists && !opts.Overwrite)
            {
                if (!Quite)
                    Console.WriteLine("The fib file already exists. Use --force to overwrite the destination");
                return 1;
            }

            using var flv_stream = input.Open(FileMode.Open, FileAccess.Read, FileShare.Read);

            if (!Quite)
                Console.WriteLine("Reading the FLV file...");

            string hash;
            if (opts.SkipHash)
            {
                hash = string.Empty;
            }
            else
            {
                using var md5 = MD5.Create();
                var bytes = md5.ComputeHash(flv_stream);
                flv_stream.Position = 0;
                hash = BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }

            var tags = FlvReader.ReadFlvFile(flv_stream);

            if (!Quite)
                Console.WriteLine("FLV file read complete. Generating the fib command file...");

            var file = new FlvInteractiveRebaseCommandFile
            {
                File = new FlvInteractiveRebaseCommandFile.FlvFile
                {
                    Hash = hash,
                    SkipHash = opts.SkipHash,
                    Path = input.FullName
                }
            };

            int index = 0;
            var memoryStream = new MemoryStream();
            file.Tags.AddRange(tags.Select(input_tag =>
            {
                FlvInteractiveRebaseCommandFile.FlvTag result;
                if (input_tag.TagType == TagType.Script)
                {
                    memoryStream.SetLength(0);
                    FlvWriter.WriteTagData(memoryStream, flv_stream, input_tag);
                    memoryStream.Position = 0;
                    var body = ScriptTagBody.Parse(memoryStream);
                    var json = body.ToJson();
                    result = new FlvInteractiveRebaseCommandFile.FlvTag
                    {
                        Command = FlvInteractiveRebaseCommandFile.FlvTagCommand.Script,
                        Index = index++,
                        TimeStamp = TimeSpan.FromMilliseconds(input_tag.TimeStamp),
                        Value = json,
                        Size = input_tag.TagSize,
                        Offset = input_tag.Position,
                        Type = input_tag.TagType,
                        Header = input_tag.Flag.HasFlag(TagFlag.Header),
                        Keyframe = input_tag.Flag.HasFlag(TagFlag.Keyframe),
                    };
                }
                else
                {
                    result = new FlvInteractiveRebaseCommandFile.FlvTag
                    {
                        Command = FlvInteractiveRebaseCommandFile.FlvTagCommand.Pick,
                        Index = index++,
                        TimeStamp = TimeSpan.FromMilliseconds(input_tag.TimeStamp),
                        Size = input_tag.TagSize,
                        Offset = input_tag.Position,
                        Type = input_tag.TagType,
                        Header = input_tag.Flag.HasFlag(TagFlag.Header),
                        Keyframe = input_tag.Flag.HasFlag(TagFlag.Keyframe),
                    };
                }

                if (result.Type == TagType.Video && opts.ShowNalu)
                {
                    var b = new byte[4];
                    flv_stream.Seek(result.Offset + 11, SeekOrigin.Begin);
                    if ((flv_stream.ReadByte() & 0x0F) == 7 && flv_stream.ReadByte() == 1)
                    {
                        result.Nalus = new List<FlvInteractiveRebaseCommandFile.FlvNalu>();
                        var end = result.Offset + 11 + result.Size;

                        flv_stream.Seek(3, SeekOrigin.Current);

                        while (true)
                        {
                            if (4 != flv_stream.Read(b)) break;
                            var size = BitConverter.ToUInt32(b.ToBE(), 0);
                            var type = flv_stream.ReadByte() & 0b00011111;
                            flv_stream.Seek(size - 1, SeekOrigin.Current);

                            result.Nalus.Add(new FlvInteractiveRebaseCommandFile.FlvNalu { Size = size, Type = type });

                            if (flv_stream.Position == end)
                            {
                                break;
                            }
                            else if (flv_stream.Position > end)
                            {
                                Console.WriteLine($"Nalu Warning: out of range. Offset: {result.Offset}, Nalu No: {result.Nalus.Count + 1}, Pos: {flv_stream.Position}");
                                break;
                            }
                        }
                    }
                }

                return result;
            }));

            using (var writer = new StreamWriter(fib.Open(FileMode.Create, FileAccess.ReadWrite, FileShare.None), new UTF8Encoding(false)))
            {
                FlvInteractiveRebaseCommandFile.Serialize(writer, file);
            }

            if (!Quite)
                Console.WriteLine("Generated successfully");

            return 0;
        }

        private static int RunBuildAndReturnExitCode(LaunchOptions.Build opts)
        {
            Quite = opts.Quite;

            return FileBuilder.RunBuildAndReturnExitCode(opts);
        }

        private static int RunExtractAndReturnExitCode(LaunchOptions.Extract opts)
        {
            Quite = opts.Quite;

            using var flv_stream = File.Open(opts.InputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var tags = FlvReader.ReadFlvFile(flv_stream, opts.TagNum + 1);

            if (tags.Length > opts.TagNum)
            {
                FlvTag tag = tags[opts.TagNum];
                if (string.IsNullOrWhiteSpace(opts.OutputPath))
                {
                    var s = new MemoryStream();
                    if (tag.TagType == TagType.Script && !opts.Byte)
                    {
                        FlvWriter.WriteTagData(s, flv_stream, tag);
                        s.Position = 0;
                        var body = ScriptTagBody.Parse(s);
                        Console.WriteLine(body.ToJson());
                    }
                    else
                    {
                        FlvWriter.WriteTag(s, flv_stream, tag);
                        var str = BitConverter.ToString(s.ToArray()).Replace("-", "");
                        str = string.Join('\n', str.SplitInParts(64));
                        Console.WriteLine(str);
                    }
                    return 0;
                }
                else
                {
                    var fi = new FileInfo(opts.OutputPath);
                    if (fi.Exists && !opts.Overwrite)
                    {
                        if (!Quite)
                            Console.WriteLine("The file already exists. Use --force to overwrite the destination");
                        return 1;
                    }

                    using var output = fi.Open(FileMode.Create, FileAccess.ReadWrite, FileShare.Read);
                    FlvWriter.WriteTag(output, flv_stream, tag);
                    return 0;
                }
            }
            else
            {
                if (!Quite)
                    Console.WriteLine($"The file contains only {tags.Length} Tags, but Tag {opts.TagNum} was requested");
                return 1;
            }
        }

        private static IEnumerable<ReadOnlyMemory<char>> SplitInParts(this string s, int partLength)
        {
            if (s == null)
                throw new ArgumentNullException(nameof(s));
            if (partLength <= 0)
                throw new ArgumentException("Part length has to be positive.", nameof(partLength));

            for (var i = 0; i < s.Length; i += partLength)
                yield return s.AsMemory().Slice(i, Math.Min(partLength, s.Length - i));
        }
    }
}
