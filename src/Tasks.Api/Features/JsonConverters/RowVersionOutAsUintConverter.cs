using System.Text.Json;
using System.Text.Json.Serialization;
using Tasks.Domain;

namespace Tasks.Api.Features.JsonConverters;

public sealed class RowVersionOutAsUintConverter : JsonConverter<RowVersion>
{
    public override RowVersion Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException($"O {nameof(RowVersionOutAsUintConverter)} é somente para saída.");

    public override void Write(Utf8JsonWriter writer, RowVersion value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value);
}