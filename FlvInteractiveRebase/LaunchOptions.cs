using CommandLine;

namespace FlvInteractiveRebase
{
    internal class LaunchOptions
    {
        [Verb("about", isDefault: true, HelpText = "About this software and usage instructions")]
        public class About
        {
            [Option('s', "skip", Default = false, HelpText = "Skip the Enter key prompt and exit directly")]
            public bool SkipReadLine { get; set; } = false;
        }

        [Verb("parse", HelpText = "Parse an FLV file into fib.xml format")]
        public class Parse
        {
            [Value(0, HelpText = "Location of the FLV file", Required = true)]
            public string InputPath { get; set; } = string.Empty;

            [Value(1, HelpText = "Location of the output file", Required = true)]
            public string FibPath { get; set; } = string.Empty;

            [Option('f', "force", Default = false, HelpText = "Overwrite the file at the output location")]
            public bool Overwrite { get; set; } = false;

            [Option("skip-hash", Default = true, HelpText = "Do not check the FLV file hash")]
            public bool SkipHash { get; set; } = false;

            [Option('q', "quite", Default = false, HelpText = "Do not print logs to the console")]
            public bool Quite { get; set; } = false;

            [Option("show-nalu", Default = false, Hidden = true)]
            public bool ShowNalu { get; set; } = false;
        }

        [Verb("build", HelpText = "Build an FLV file from fib.xml")]
        public class Build
        {
            [Value(0, HelpText = "Location of the fib.xml file", Required = true)]
            public string FibPath { get; set; } = string.Empty;

            [Value(1, HelpText = "FLV output location", Required = true)]
            public string OutputPath { get; set; } = string.Empty;

            [Option('f', "force", Default = false, HelpText = "Overwrite the file at the output location")]
            public bool Overwrite { get; set; } = false;

            [Option('q', "quite", Default = false, HelpText = "Do not print logs to the console")]
            public bool Quite { get; set; } = false;
        }

        [Verb("extract", HelpText = "Extract an FLV Tag from an FLV file")]
        public class Extract
        {
            [Value(0, HelpText = "Location of the FLV file", Required = true)]
            public string InputPath { get; set; } = string.Empty;

            [Value(1, HelpText = "Zero-based Tag index", Required = true, Default = 0u)]
            public uint TagNum { get; set; } = 0;

            [Value(2, HelpText = "Tag output location", Required = false)]
            public string OutputPath { get; set; } = string.Empty;

            [Option('b', "byte", Default = false, HelpText = "Output Script Tag data as binary instead of JSON")]
            public bool Byte { get; set; } = false;

            [Option('f', "force", Default = false, HelpText = "Overwrite the file at the output location")]
            public bool Overwrite { get; set; } = false;

            [Option('q', "quite", Default = false, HelpText = "Do not print logs to the console")]
            public bool Quite { get; set; } = false;
        }
    }
}
