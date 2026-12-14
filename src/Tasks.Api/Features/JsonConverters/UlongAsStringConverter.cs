using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tasks.Api.Features.JsonConverters;

public sealed class UlongAsStringConverter : JsonConverter<ulong>
{
    public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String
            && ulong.TryParse(reader.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            return value;

        throw new JsonException("O campo espera em formato de string, exemplo: \"123456789012345678\".");
    }

    public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}