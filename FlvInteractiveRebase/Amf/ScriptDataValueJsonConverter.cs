using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace FlvInteractiveRebase.Amf
{
    public sealed class ScriptDataValueJsonConverter : JsonConverter<IScriptDataValue>
    {
        public override IScriptDataValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(nameof(IScriptDataValue.Type), out var typeProperty)
                || typeProperty.ValueKind != JsonValueKind.String
                || !Enum.TryParse(typeProperty.GetString(), true, out IScriptDataValue.ScriptDataValueType type))
            {
                throw new JsonException("Script data value must have a valid Type discriminator.");
            }

            return type switch
            {
                IScriptDataValue.ScriptDataValueType.Number => Deserialize<IScriptDataValue.Number>(root),
                IScriptDataValue.ScriptDataValueType.Boolean => Deserialize<IScriptDataValue.Boolean>(root),
                IScriptDataValue.ScriptDataValueType.String => Deserialize<IScriptDataValue.String>(root),
                IScriptDataValue.ScriptDataValueType.Object => Deserialize<IScriptDataValue.Object>(root),
                IScriptDataValue.ScriptDataValueType.Null => Deserialize<IScriptDataValue.Null>(root),
                IScriptDataValue.ScriptDataValueType.Undefined => Deserialize<IScriptDataValue.Undefined>(root),
                IScriptDataValue.ScriptDataValueType.Reference => Deserialize<IScriptDataValue.Reference>(root),
                IScriptDataValue.ScriptDataValueType.EcmaArray => Deserialize<IScriptDataValue.EcmaArray>(root),
                IScriptDataValue.ScriptDataValueType.StrictArray => Deserialize<IScriptDataValue.StrictArray>(root),
                IScriptDataValue.ScriptDataValueType.Date => Deserialize<IScriptDataValue.Date>(root),
                IScriptDataValue.ScriptDataValueType.LongString => Deserialize<IScriptDataValue.LongString>(root),
                _ => throw new JsonException($"Unsupported script data value type '{type}'.")
            };
        }

        public override void Write(Utf8JsonWriter writer, IScriptDataValue value, JsonSerializerOptions options)
        {
            switch (value)
            {
                case IScriptDataValue.Number number:
                    JsonSerializer.Serialize(writer, number, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Number>());
                    break;
                case IScriptDataValue.Boolean boolean:
                    JsonSerializer.Serialize(writer, boolean, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Boolean>());
                    break;
                case IScriptDataValue.String text:
                    JsonSerializer.Serialize(writer, text, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.String>());
                    break;
                case IScriptDataValue.Object obj:
                    JsonSerializer.Serialize(writer, obj, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Object>());
                    break;
                case IScriptDataValue.Null nullValue:
                    JsonSerializer.Serialize(writer, nullValue, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Null>());
                    break;
                case IScriptDataValue.Undefined undefined:
                    JsonSerializer.Serialize(writer, undefined, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Undefined>());
                    break;
                case IScriptDataValue.Reference reference:
                    JsonSerializer.Serialize(writer, reference, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Reference>());
                    break;
                case IScriptDataValue.EcmaArray ecmaArray:
                    JsonSerializer.Serialize(writer, ecmaArray, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.EcmaArray>());
                    break;
                case IScriptDataValue.StrictArray strictArray:
                    JsonSerializer.Serialize(writer, strictArray, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.StrictArray>());
                    break;
                case IScriptDataValue.Date date:
                    JsonSerializer.Serialize(writer, date, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.Date>());
                    break;
                case IScriptDataValue.LongString longString:
                    JsonSerializer.Serialize(writer, longString, ScriptDataValueJsonHelpers.GetTypeInfo<IScriptDataValue.LongString>());
                    break;
                default:
                    throw new JsonException($"Unsupported script data value type '{value.GetType()}'.");
            }
        }

        private static T Deserialize<T>(JsonElement element)
            where T : class, IScriptDataValue =>
            element.Deserialize(ScriptDataValueJsonHelpers.GetTypeInfo<T>())
            ?? throw new JsonException($"Could not deserialize script data value as '{typeof(T).Name}'.");
    }

    public sealed class ScriptDataValueObjectJsonConverter : JsonConverter<IScriptDataValue.Object>
    {
        public override IScriptDataValue.Object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var value = root.TryGetProperty(nameof(IScriptDataValue.Object.Value), out var valueProperty)
                ? valueProperty.Deserialize(ScriptDataValueJsonHelpers.DictionaryTypeInfo)
                : new Dictionary<string, IScriptDataValue>();
            return new IScriptDataValue.Object { Value = value! };
        }

        public override void Write(Utf8JsonWriter writer, IScriptDataValue.Object value, JsonSerializerOptions options) =>
            WriteDictionary(writer, value.Type, value.Value, options);

        internal static void WriteDictionary(
            Utf8JsonWriter writer,
            IScriptDataValue.ScriptDataValueType type,
            Dictionary<string, IScriptDataValue> value,
            JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString(nameof(IScriptDataValue.Type), type.ToString());
            writer.WritePropertyName(nameof(IScriptDataValue.Object.Value));
            JsonSerializer.Serialize(writer, value, ScriptDataValueJsonHelpers.DictionaryTypeInfo);
            writer.WriteEndObject();
        }
    }

    public sealed class ScriptDataValueEcmaArrayJsonConverter : JsonConverter<IScriptDataValue.EcmaArray>
    {
        public override IScriptDataValue.EcmaArray Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var value = root.TryGetProperty(nameof(IScriptDataValue.EcmaArray.Value), out var valueProperty)
                ? valueProperty.Deserialize(ScriptDataValueJsonHelpers.DictionaryTypeInfo)
                : new Dictionary<string, IScriptDataValue>();
            return new IScriptDataValue.EcmaArray { Value = value! };
        }

        public override void Write(Utf8JsonWriter writer, IScriptDataValue.EcmaArray value, JsonSerializerOptions options) =>
            ScriptDataValueObjectJsonConverter.WriteDictionary(writer, value.Type, value.Value, options);
    }

    public sealed class ScriptDataValueStrictArrayJsonConverter : JsonConverter<IScriptDataValue.StrictArray>
    {
        public override IScriptDataValue.StrictArray Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var value = root.TryGetProperty(nameof(IScriptDataValue.StrictArray.Value), out var valueProperty)
                ? valueProperty.Deserialize(ScriptDataValueJsonHelpers.ListTypeInfo)
                : new List<IScriptDataValue>();
            return new IScriptDataValue.StrictArray { Value = value! };
        }

        public override void Write(Utf8JsonWriter writer, IScriptDataValue.StrictArray value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString(nameof(IScriptDataValue.Type), value.Type.ToString());
            writer.WritePropertyName(nameof(IScriptDataValue.StrictArray.Value));
            JsonSerializer.Serialize(writer, value.Value, ScriptDataValueJsonHelpers.ListTypeInfo);
            writer.WriteEndObject();
        }
    }

    public sealed class ScriptDataValueStringJsonConverter : JsonConverter<IScriptDataValue.String>
    {
        public override IScriptDataValue.String Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new() { Value = ScriptDataValueJsonHelpers.ReadRequiredString(ref reader) };

        public override void Write(Utf8JsonWriter writer, IScriptDataValue.String value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString(nameof(IScriptDataValue.Type), value.Type.ToString());
            writer.WriteString(nameof(IScriptDataValue.String.Value), value.Value);
            writer.WriteEndObject();
        }
    }

    public sealed class ScriptDataValueLongStringJsonConverter : JsonConverter<IScriptDataValue.LongString>
    {
        public override IScriptDataValue.LongString Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            new() { Value = ScriptDataValueJsonHelpers.ReadRequiredString(ref reader) };

        public override void Write(Utf8JsonWriter writer, IScriptDataValue.LongString value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString(nameof(IScriptDataValue.Type), value.Type.ToString());
            writer.WriteString(nameof(IScriptDataValue.LongString.Value), value.Value);
            writer.WriteEndObject();
        }
    }

    internal static class ScriptDataValueJsonHelpers
    {
        internal static JsonTypeInfo<Dictionary<string, IScriptDataValue>> DictionaryTypeInfo =>
            GetTypeInfo<Dictionary<string, IScriptDataValue>>();

        internal static JsonTypeInfo<List<IScriptDataValue>> ListTypeInfo =>
            GetTypeInfo<List<IScriptDataValue>>();

        internal static JsonTypeInfo<T> GetTypeInfo<T>() =>
            (JsonTypeInfo<T>)(ScriptTagJsonContext.Default.GetTypeInfo(typeof(T))
                ?? throw new JsonException($"No generated JSON metadata for '{typeof(T)}'."));

        internal static string ReadRequiredString(ref Utf8JsonReader reader)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            if (!root.TryGetProperty("Value", out var value) || value.ValueKind != JsonValueKind.String)
            {
                throw new JsonException("Script data string must have a non-null Value.");
            }
            return value.GetString()!;
        }
    }

    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(ScriptTagBody))]
    [JsonSerializable(typeof(IScriptDataValue.Number), TypeInfoPropertyName = "AmfNumber")]
    [JsonSerializable(typeof(IScriptDataValue.Boolean), TypeInfoPropertyName = "AmfBoolean")]
    [JsonSerializable(typeof(IScriptDataValue.String), TypeInfoPropertyName = "AmfString")]
    [JsonSerializable(typeof(IScriptDataValue.Object), TypeInfoPropertyName = "AmfObject")]
    [JsonSerializable(typeof(IScriptDataValue.Null), TypeInfoPropertyName = "AmfNull")]
    [JsonSerializable(typeof(IScriptDataValue.Undefined), TypeInfoPropertyName = "AmfUndefined")]
    [JsonSerializable(typeof(IScriptDataValue.Reference), TypeInfoPropertyName = "AmfReference")]
    [JsonSerializable(typeof(IScriptDataValue.EcmaArray), TypeInfoPropertyName = "AmfEcmaArray")]
    [JsonSerializable(typeof(IScriptDataValue.StrictArray), TypeInfoPropertyName = "AmfStrictArray")]
    [JsonSerializable(typeof(IScriptDataValue.Date), TypeInfoPropertyName = "AmfDate")]
    [JsonSerializable(typeof(IScriptDataValue.LongString), TypeInfoPropertyName = "AmfLongString")]
    [JsonSerializable(typeof(Dictionary<string, IScriptDataValue>), TypeInfoPropertyName = "AmfValueDictionary")]
    [JsonSerializable(typeof(List<IScriptDataValue>), TypeInfoPropertyName = "AmfValueList")]
    internal partial class ScriptTagJsonContext : JsonSerializerContext
    {
    }
}
