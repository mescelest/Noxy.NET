using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Where a synced list comes from. The answer is "not modified" when the ETag is still the list's own.
public interface IListSource<T>
{
    Task<ApiResponse<List<T>>> Fetch(string? eTag);
}
