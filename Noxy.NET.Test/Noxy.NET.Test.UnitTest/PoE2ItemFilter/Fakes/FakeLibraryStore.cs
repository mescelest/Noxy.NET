using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// The library is kept in memory, and every write is counted.
public sealed class FakeLibraryStore : ILibraryStore
{
    public Library Stored { get; set; } = new();

    public List<Library> WrittenList { get; } = [];

    public Exception? ReadFailure { get; set; }
    public Action? Reading { get; set; }

    public Task<Library> Read()
    {
        Reading?.Invoke();

        return ReadFailure is null ? Task.FromResult(Stored) : Task.FromException<Library>(ReadFailure);
    }

    public Exception? WriteFailure { get; set; }

    public Task Write(Library library)
    {
        if (WriteFailure is not null) return Task.FromException(WriteFailure);

        WrittenList.Add(library);
        Stored = library;

        return Task.CompletedTask;
    }
}
