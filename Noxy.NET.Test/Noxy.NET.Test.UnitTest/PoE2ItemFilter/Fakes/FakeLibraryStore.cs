using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// The library is kept in memory, and every write is counted.
public sealed class FakeLibraryStore : ILibraryStore
{
    public Library Stored { get; set; } = new();

    public List<Library> WrittenList { get; } = [];

    public Task<Library> Read() => Task.FromResult(Stored);

    public Task Write(Library library)
    {
        WrittenList.Add(library);
        Stored = library;

        return Task.CompletedTask;
    }
}
