using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tasks.Api.Features.JsonConverters;

public sealed class UlongOutAsStringConverter : JsonConverter<ulong>
{
    public override ulong Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException($"O {nameof(UlongOutAsStringConverter)} é somente para saída.");

    public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}