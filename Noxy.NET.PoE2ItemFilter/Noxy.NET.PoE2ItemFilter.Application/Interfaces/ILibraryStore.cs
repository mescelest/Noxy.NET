using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// Where the library is kept between runs.
public interface ILibraryStore
{
    // The library on disk. An empty one when there is none, or the file is damaged (the file is kept under another name, never deleted).
    // The first run after the library existed: a recovery copy of the old kind becomes the library.
    Task<Library> Read();

    Task Write(Library library);
}
