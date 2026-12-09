using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Models;

// The filter that was open, kept while it has changes that were not saved to a file. SavedAt is when this copy was written.
public sealed record RecoveryCopy(Filter Filter, DateTimeOffset SavedAt);
