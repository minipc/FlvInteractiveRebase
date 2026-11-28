using CommandLine;
using CommandLine.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FlvInteractiveRebase
{
    internal class FibSentenceBuilder : SentenceBuilder
    {
        internal static readonly FibSentenceBuilder Singleton = new FibSentenceBuilder();

        private FibSentenceBuilder()
        {
        }

        public override Func<string> RequiredWord => () => "Required.";

        public override Func<string> ErrorsHeadingText => () => "Errors:";

        public override Func<string> UsageHeadingText => () => "Usage:";

        public override Func<string> OptionGroupWord => () => "Group";

        public override Func<bool, string> HelpCommandText => isOption => isOption ? "Display help." : "Display detailed information for a command.";

        public override Func<bool, string> VersionCommandText => _ => "Display version information.";

        public override Func<Error, string> FormatError => error =>
        {
            return error.Tag switch
            {
                ErrorType.BadFormatTokenError => $"Cannot recognize '{((BadFormatTokenError)error).Token}'.",
                ErrorType.MissingValueOptionError => $"Option '{((MissingValueOptionError)error).NameInfo.NameText}' has no value.",
                ErrorType.UnknownOptionError => $"Unknown option '{ ((UnknownOptionError)error).Token }'.",
                ErrorType.MissingRequiredOptionError => ((MissingRequiredOptionError)error).NameInfo.Equals(NameInfo.EmptyName) ? "A required option is missing." : $"Required option '{((MissingRequiredOptionError)error).NameInfo.NameText }' was not provided.",
                ErrorType.BadFormatConversionError => ((BadFormatConversionError)error).NameInfo.Equals(NameInfo.EmptyName) ? "A value not bound to option name is defined with a bad format." : "Option '" + ((BadFormatConversionError)error).NameInfo.NameText + "' is defined with a bad format.",
                ErrorType.SequenceOutOfRangeError => ((SequenceOutOfRangeError)error).NameInfo.Equals(NameInfo.EmptyName) ? "A sequence value not bound to option name is defined with few items than equired." : "A sequence option '" + ((SequenceOutOfRangeError)error).NameInfo.NameText + "' is defined with fewer or more items than required.",
                ErrorType.BadVerbSelectedError => $"Command '{((BadVerbSelectedError)error).Token}' does not exist.",
                ErrorType.NoVerbSelectedError => "No command was selected.",
                ErrorType.RepeatedOptionError => $"Option '{((RepeatedOptionError)error).NameInfo.NameText}' was provided more than once.",
                ErrorType.SetValueExceptionError => "An error occurred while setting the option value '" + (((SetValueExceptionError)error).NameInfo.NameText + "': ", ((SetValueExceptionError)error).Exception.Message),
                ErrorType.MissingGroupOptionError => $"At least one option from group '{((MissingGroupOptionError)error).Group}' ({string.Join(", ", ((MissingGroupOptionError)error).Names.Select(n => n.NameText))}) must be provided.",
                ErrorType.GroupOptionAmbiguityError => "Both SetName and Group are not allowed in option: (" + ((GroupOptionAmbiguityError)error).Option.NameText + ")",
                ErrorType.MultipleDefaultVerbsError => MultipleDefaultVerbsError.ErrorMessage,
                _ => throw new InvalidOperationException(),
            };
        };

        public override Func<IEnumerable<MutuallyExclusiveSetError>, string> FormatMutuallyExclusiveSetErrors => errors =>
        {
            var bySet = from e in errors
                        group e by e.SetName into g
                        select new { SetName = g.Key, Errors = g.ToList() };

            var msgs = bySet.Select(
                set =>
                {
                    var names = string.Join(
                        string.Empty,
                        (from e in set.Errors select "'" + e.NameInfo.NameText + "', ").ToArray());
                    var namesCount = set.Errors.Count();

                    var incompat = string.Join(
                        string.Empty,
                        (from x in
                             (from s in bySet where !s.SetName.Equals(set.SetName) from e in s.Errors select e)
                            .Distinct()
                         select "'" + x.NameInfo.NameText + "', ").ToArray());

                    return
                        new StringBuilder("Options")
                                .Append(": ")
                                .Append(names[0..^2])
                                .Append(" are incompatible with: ")
                                .Append(incompat[0..^2])
                                .Append(".")
                            .ToString();
                }).ToArray();
            return string.Join(Environment.NewLine, msgs);
        };
    }
}
