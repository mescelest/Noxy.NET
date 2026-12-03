using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public class FakeMetadataActionService(List<string> callLog) : IMetadataActionService
{
    // Kinds whose Apply throws, with what it throws.
    public Dictionary<MetadataKindEnum, Exception> FailureMap { get; } = [];

    public List<(MetadataKindEnum Kind, List<MetadataChange> ChangeList)> ApplyList { get; } = [];

    public bool IsBusy => false;

    public event Action? BusyChanged { add { } remove { } }

    public Task Apply(MetadataKindEnum kind, List<MetadataChange> changeList)
    {
        ApplyList.Add((kind, changeList));
        callLog.Add(kind.ToString());
        if (FailureMap.TryGetValue(kind, out Exception? failure)) throw failure;

        return Task.CompletedTask;
    }

    public Task<Guid> Create(MetadataKindEnum kind, string name, List<Guid>? albumArtistIDList) => throw new NotSupportedException();

    public Task Rename(MetadataKindEnum kind, Guid id, string name, List<Guid>? albumArtistIDList) => throw new NotSupportedException();

    public Task SetWeight(MetadataKindEnum kind, Guid id, int weight) => throw new NotSupportedException();

    public Task Delete(MetadataKindEnum kind, Guid id) => throw new NotSupportedException();

    public Task Merge(MetadataKindEnum kind, Guid sourceID, Guid targetID) => throw new NotSupportedException();

    public Task MergeList(MetadataKindEnum kind, List<Guid> sourceIDList, Guid targetID) => throw new NotSupportedException();

    public Task SetAlbumArt(Guid albumID, byte[] picture, string contentType) => throw new NotSupportedException();
}
