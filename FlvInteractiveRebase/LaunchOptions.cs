using System;
using System.CommandLine;
using System.CommandLine.Parsing;

namespace FlvInteractiveRebase
{
    internal static class LaunchOptions
    {
        internal static RootCommand CreateCommand()
        {
            var root = new RootCommand();
            var about = CreateAboutCommand();
            var parse = CreateParseCommand();
            var build = CreateBuildCommand();
            var extract = CreateExtractCommand();
            var help = CreateHelpCommand(root, about, parse, build, extract);

            root.SetAction(_ => Program.RunAboutAndReturnExitCode(new About()));
            root.Subcommands.Add(about);
            root.Subcommands.Add(parse);
            root.Subcommands.Add(build);
            root.Subcommands.Add(extract);
            root.Subcommands.Add(help);

            return root;
        }

        private static Command CreateAboutCommand()
        {
            var command = new Command("about", "About this software and usage instructions");
            var skip = new Option<bool>("--skip", "-s")
            {
                Description = "Skip the Enter key prompt and exit directly"
            };
            command.Options.Add(skip);
            command.SetAction(result => Program.RunAboutAndReturnExitCode(new About
            {
                SkipReadLine = result.GetValue(skip)
            }));
            return command;
        }

        private static Command CreateParseCommand()
        {
            var command = new Command("parse", "Parse an FLV file into fib.xml format");
            var input = RequiredPathArgument("InputPath", "Location of the FLV file");
            var output = RequiredPathArgument("FibPath", "Location of the output file");
            var force = new Option<bool>("--force", "-f")
            {
                Description = "Overwrite the file at the output location"
            };
            var skipHash = new Option<bool>("--skip-hash")
            {
                Description = "Do not check the FLV file hash",
                DefaultValueFactory = _ => true
            };
            var quite = QuiteOption();
            var showNalu = new Option<bool>("--show-nalu") { Hidden = true };

            command.Arguments.Add(input);
            command.Arguments.Add(output);
            command.Options.Add(force);
            command.Options.Add(skipHash);
            command.Options.Add(quite);
            command.Options.Add(showNalu);
            command.SetAction(result => Program.RunParseAndReturnExitCode(new Parse
            {
                InputPath = result.GetValue(input) ?? string.Empty,
                FibPath = result.GetValue(output) ?? string.Empty,
                Overwrite = result.GetValue(force),
                SkipHash = result.GetValue(skipHash),
                Quite = result.GetValue(quite),
                ShowNalu = result.GetValue(showNalu)
            }));
            return command;
        }

        private static Command CreateBuildCommand()
        {
            var command = new Command("build", "Build an FLV file from fib.xml");
            var input = RequiredPathArgument("FibPath", "Location of the fib.xml file");
            var output = RequiredPathArgument("OutputPath", "FLV output location");
            var force = new Option<bool>("--force", "-f")
            {
                Description = "Overwrite the file at the output location"
            };
            var quite = QuiteOption();

            command.Arguments.Add(input);
            command.Arguments.Add(output);
            command.Options.Add(force);
            command.Options.Add(quite);
            command.SetAction(result => Program.RunBuildAndReturnExitCode(new Build
            {
                FibPath = result.GetValue(input) ?? string.Empty,
                OutputPath = result.GetValue(output) ?? string.Empty,
                Overwrite = result.GetValue(force),
                Quite = result.GetValue(quite)
            }));
            return command;
        }

        private static Command CreateExtractCommand()
        {
            var command = new Command("extract", "Extract an FLV Tag from an FLV file");
            var input = RequiredPathArgument("InputPath", "Location of the FLV file");
            var tagNumber = new Argument<uint>("TagNum")
            {
                Description = "Zero-based Tag index",
                Arity = ArgumentArity.ExactlyOne,
                HelpName = "TagNum"
            };
            var output = new Argument<string>("OutputPath")
            {
                Description = "Tag output location",
                Arity = ArgumentArity.ZeroOrOne,
                DefaultValueFactory = _ => string.Empty,
                HelpName = "OutputPath"
            };
            var byteOption = new Option<bool>("--byte", "-b")
            {
                Description = "Output Script Tag data as binary instead of JSON"
            };
            var force = new Option<bool>("--force", "-f")
            {
                Description = "Overwrite the file at the output location"
            };
            var quite = QuiteOption();

            command.Arguments.Add(input);
            command.Arguments.Add(tagNumber);
            command.Arguments.Add(output);
            command.Options.Add(byteOption);
            command.Options.Add(force);
            command.Options.Add(quite);
            command.SetAction(result => Program.RunExtractAndReturnExitCode(new Extract
            {
                InputPath = result.GetValue(input) ?? string.Empty,
                TagNum = result.GetValue(tagNumber),
                OutputPath = result.GetValue(output) ?? string.Empty,
                Byte = result.GetValue(byteOption),
                Overwrite = result.GetValue(force),
                Quite = result.GetValue(quite)
            }));
            return command;
        }

        private static Command CreateHelpCommand(
            RootCommand root,
            Command about,
            Command parse,
            Command build,
            Command extract)
        {
            var command = new Command("help", "Display detailed information for a command");
            var target = new Argument<string>("command")
            {
                Arity = ArgumentArity.ZeroOrOne,
                DefaultValueFactory = _ => string.Empty
            };
            command.Arguments.Add(target);
            command.SetAction(result =>
            {
                var name = result.GetValue(target);
                var helpTarget = name switch
                {
                    "" => root,
                    "about" => about,
                    "parse" => parse,
                    "build" => build,
                    "extract" => extract,
                    _ => null
                };
                if (helpTarget is null)
                {
                    Console.Error.WriteLine($"Command '{name}' does not exist.");
                    return 1;
                }

                return CommandLineParser.Parse(helpTarget, new[] { "--help" }).Invoke();
            });
            return command;
        }

        private static Argument<string> RequiredPathArgument(string name, string description) =>
            new(name)
            {
                Description = description,
                Arity = ArgumentArity.ExactlyOne,
                HelpName = name
            };

        private static Option<bool> QuiteOption() =>
            new("--quite", "-q")
            {
                Description = "Do not print logs to the console"
            };

        internal class About
        {
            public bool SkipReadLine { get; set; }
        }

        internal class Parse
        {
            public string InputPath { get; set; } = string.Empty;
            public string FibPath { get; set; } = string.Empty;
            public bool Overwrite { get; set; }
            public bool SkipHash { get; set; } = true;
            public bool Quite { get; set; }
            public bool ShowNalu { get; set; }
        }

        internal class Build
        {
            public string FibPath { get; set; } = string.Empty;
            public string OutputPath { get; set; } = string.Empty;
            public bool Overwrite { get; set; }
            public bool Quite { get; set; }
        }

        internal class Extract
        {
            public string InputPath { get; set; } = string.Empty;
            public uint TagNum { get; set; }
            public string OutputPath { get; set; } = string.Empty;
            public bool Byte { get; set; }
            public bool Overwrite { get; set; }
            public bool Quite { get; set; }
        }
    }
}
