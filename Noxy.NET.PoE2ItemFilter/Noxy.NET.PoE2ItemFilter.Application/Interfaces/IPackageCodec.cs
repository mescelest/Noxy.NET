using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The content of a publication's version as it is sent and kept.
public interface IPackageCodec
{
    string Write(LibraryExport export);

    // Null when it is not a package.
    LibraryExport? Read(string json);

    // Tells two contents apart: the same for the same items.
    string HashOf(LibraryExport export);

    // The root and everything below it, each once, and nothing else.
    bool IsValid(string json, LibraryItemKindEnum rootKind, Guid rootID);
}
