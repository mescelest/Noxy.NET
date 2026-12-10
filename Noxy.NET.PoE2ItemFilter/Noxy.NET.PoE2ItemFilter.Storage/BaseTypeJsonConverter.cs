using System.Text.Json;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// A base type is written as its ID alone, and read back as the model the game data has for it.
public class BaseTypeJsonConverter(IBaseTypeCatalog catalog) : JsonConverter<BaseType>
{
    public override BaseType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => catalog.Data.Get(reader.GetGuid());

    public override void Write(Utf8JsonWriter writer, BaseType value, JsonSerializerOptions options) => writer.WriteStringValue(value.ID);
}
