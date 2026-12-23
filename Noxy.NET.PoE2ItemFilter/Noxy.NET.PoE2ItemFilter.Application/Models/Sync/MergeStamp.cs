using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// The two versions of one item that an answer was given about: when either changes, it is asked again.
public sealed record MergeStamp(LibraryItemKey Key, string? MineJson, string? TheirsJson);
