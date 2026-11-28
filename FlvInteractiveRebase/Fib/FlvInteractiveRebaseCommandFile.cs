using FlvInteractiveRebase.Flv;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace FlvInteractiveRebase.Fib
{
    public class FlvInteractiveRebaseCommandFile
    {
        public static readonly string InlineFileName = ".";
        private static readonly XmlSerializer xmlSerializer = new XmlSerializer(typeof(FlvInteractiveRebaseCommandFile));
        private const string COMMENT = @"
File description

This XML file is the command file for fib (FlvInteractiveRebase).
Use ./fib build to generate an FLV file from the contents of this file.
If you need to share this file, compressing it into an archive is strongly recommended because it can significantly reduce file size.

The following fields are defined for each Tag:

Command is the operation to perform on this Tag. Options:
- D, Drop: discard the Tag; you can also delete the entire Tag element directly
- P, Pick: use the Tag
- I, Inline: generate a Tag from a HEX string. TIP: the content is the result of running ./fib extract without an output path
- S, Script: generate a Tag from Script Tag JSON

Index is the Tag index in the original FLV file. Note that this is *not* the index in the new file.

TimeStamp is the timestamp used for the Tag in the new file. The format is an ISO 8601 duration.
https://en.wikipedia.org/wiki/ISO_8601#Durations

From makes fib obtain the Tag from another FLV file (see the examples below).
Raw makes fib read a standalone Tag from another file (see the examples below).

Only the five parameters above affect the generated FLV file.
The five parameters below are for display only and do not affect the generated file.

Type is the Tag type (Script, Audio, Video).
Size is the Tag data size, excluding the 11-byte Tag Header.
Offset is the starting position of the Tag in the original file.

Header being true indicates that this is a Header Tag.
Keyframe being true indicates that this is a keyframe.

Examples:
<Tag Command=""Pick"" Index=""0"" TimeStamp=""PT0S"" Type=""Script"" Size=""1094"" Offset=""13"" />
<Tag Command=""Drop"" Index=""0"" TimeStamp=""PT0S"" Type=""Script"" Size=""1094"" Offset=""13"" />
<Tag Command=""D"" Index=""0"" TimeStamp=""PT0S"" Type=""Script"" Size=""1094"" Offset=""13"" />
<Tag Command=""Pick"" Index=""2"" TimeStamp=""PT0S"" Type=""Video"" Size=""34"" Offset=""1160"" Keyframe=""true"" Header=""true"" />
<Tag Command=""P"" Index=""1"" TimeStamp=""PT0S"" From=""D:\Video\AnotherVideo.flv"" />
<Tag Command=""P"" Index=""0"" TimeStamp=""PT0S"" Raw=""D:\Video\StandaloneTag.blob"" />
";

        [XmlElement("Source")]
        public FlvFile File { get; set; } = new FlvFile();

        [XmlAnyElement("TagsXmlComment")]
        public XmlComment TagsXmlComment { get { return new XmlDocument().CreateComment(COMMENT); } set { } }

        public List<FlvTag> Tags { get; set; } = new List<FlvTag>();

        public static void Serialize(TextWriter textWriter, FlvInteractiveRebaseCommandFile file) => xmlSerializer.Serialize(textWriter, file);

        public static FlvInteractiveRebaseCommandFile Deserialize(TextReader textReader)
        {
            if (xmlSerializer.Deserialize(textReader) is FlvInteractiveRebaseCommandFile file)
                return file;
            else
                throw new FibException("The input file is not a fib command file");
        }

        public class FlvFile
        {
            [XmlAttribute, DefaultValue(false)]
            public bool SkipHash { get; set; }

            [XmlAttribute, DefaultValue("")]
            public string Hash { get; set; } = string.Empty;

            [XmlText]
            public string Path { get; set; } = string.Empty;
        }

        public enum FlvTagCommand
        {
            Drop = 0,
            D = 0,
            Pick = 1,
            P = 1,
            Inline = 2,
            I = 2,
            Script = 3,
            S = 3,
        }

        [XmlType("Tag")]
        public class FlvTag
        {
            [XmlAttribute]
            public FlvTagCommand Command { get; set; } = FlvTagCommand.Drop;

            [XmlAttribute]
            public int Index { get; set; } = -1;

            [XmlAttribute]
            public TimeSpan TimeStamp { get; set; }

            [XmlAttribute]
            public TagType Type { get; set; } = TagType.Unknown;

            [XmlAttribute]
            public int Size { get; set; } = -1;

            [XmlAttribute]
            public long Offset { get; set; } = 0;

            [XmlAttribute, DefaultValue(false)]
            public bool Keyframe { get; set; } = false;

            [XmlAttribute, DefaultValue(false)]
            public bool Header { get; set; } = false;

            [XmlText, DefaultValue("")]
            public string Value { get; set; } = string.Empty;

            [XmlAttribute("From"), DefaultValue("")]
            public string FromFlvPath { get; set; } = string.Empty;

            [XmlAttribute("Raw"), DefaultValue("")]
            public string FromTagPath { get; set; } = string.Empty;

            [XmlElement("Nalu")]
            public List<FlvNalu> Nalus { get; set; } = new List<FlvNalu>();

            [XmlIgnore]
            public TagFrom From
            {
                get
                {
                    if (!string.IsNullOrWhiteSpace(FromFlvPath))
                        return TagFrom.File;
                    if (!string.IsNullOrWhiteSpace(FromTagPath))
                        return TagFrom.Tag;
                    return TagFrom.Main;
                }
            }
        }

        [XmlType("Nalu")]
        public class FlvNalu
        {
            [XmlAttribute]
            public int Type { get; set; }
            [XmlAttribute]
            public uint Size { get; set; }
        }

        public enum TagFrom
        {
            Main,
            File,
            Tag,
        }
    }
}
