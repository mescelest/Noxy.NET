using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// One color of the library as the table lists it: its type and how many blocks use it.
public sealed record ColorListRow(FilterColorTypeEnum Type, FilterColor Color, int UsageCount)
{
    // A color the user left without a name goes by the caller's word for it, in the row as in the search and the sort.
    public string NameShown(string unnamed) => string.IsNullOrWhiteSpace(Color.Name) ? unnamed : Color.Name;
}
