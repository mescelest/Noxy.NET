using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

// Another filter takes the place of the open one.
public record ReplaceFilterAction(Filter Filter);

// A group, or a block, from a file joins the filter, with the colors it uses.
public record MergeGroupAction(FilterGroup Group, IReadOnlyList<FilterColorExport> ColorList);
public record MergeBlockAction(Guid GroupID, FilterBlock Block, IReadOnlyList<FilterColorExport> ColorList);
