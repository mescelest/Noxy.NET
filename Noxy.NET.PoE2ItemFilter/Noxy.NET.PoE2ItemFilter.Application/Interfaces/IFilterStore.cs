using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// How a filter, or a group of one, becomes text in a file and back, and where the copy of the open filter is kept.
public interface IFilterStore
{
    string SerializeFilter(Filter filter);

    // Null when the text is not a filter.
    Filter? DeserializeFilter(string json);

    string SerializeGroup(FilterGroupExport package);

    // Null when the text is not an exported group.
    FilterGroupExport? DeserializeGroup(string json);

    Task WriteRecovery(Filter filter);

    // Null when there is no copy, or it cannot be read: a damaged copy never stops the app.
    Task<RecoveryCopy?> ReadRecovery();

    Task DeleteRecovery();
}
