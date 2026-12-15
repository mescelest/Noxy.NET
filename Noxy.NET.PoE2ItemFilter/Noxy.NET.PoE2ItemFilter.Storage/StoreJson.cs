using System.Text.Json;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// How every file of the app is written, so a library file and an export read each other.
internal static class StoreJson
{
    public static JsonSerializerOptions Options(IBaseTypeCatalog catalog) => new()
    {
        WriteIndented = true,
        ReferenceHandler = ReferenceHandler.Preserve,
        Converters = { new JsonStringEnumConverter(), new BaseTypeJsonConverter(catalog) }
    };
}
