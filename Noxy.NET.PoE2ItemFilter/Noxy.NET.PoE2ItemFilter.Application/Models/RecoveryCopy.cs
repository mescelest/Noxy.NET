using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Models;

// The library as it was when the app last stopped, kept while it has changes that were not written to library.json. SavedAt is when this copy was written.
public sealed record RecoveryCopy(Library Library, DateTimeOffset SavedAt);
