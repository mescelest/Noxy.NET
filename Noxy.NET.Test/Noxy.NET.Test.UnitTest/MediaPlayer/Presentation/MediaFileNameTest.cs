using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.MetadataList;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class MediaFileNameTest
{
    private static readonly Guid Ida = Guid.NewGuid();
    private static readonly Guid Idb = Guid.NewGuid();

    private static ResponseArtist Artist(Guid id, string name) => new() { ID = id, Name = name, MediaFileCount = 1, TimeModified = DateTime.UtcNow };

    private static Dictionary<Guid, MetadataItem> Map()
    {
        return new FeatureMetadataListState { ArtistList = [Artist(Ida, "A"), Artist(Idb, "B")] }.ItemMapOf(MetadataKindEnum.Artist);
    }

    [Fact]
    public void ToItemList_KeepsTheOrderOfTheIDs()
    {
        List<MetadataItem> itemList = new List<Guid> { Idb, Ida }.ToItemList(Map());

        Assert.Equal(["B", "A"], itemList.Select(x => x.Name));
    }

    [Fact]
    public void ToItemList_LeavesOutAnIDThatIsNotInTheMap()
    {
        List<MetadataItem> itemList = new List<Guid> { Ida, Guid.NewGuid() }.ToItemList(Map());

        Assert.Equal(Ida, Assert.Single(itemList).ID);
    }

    [Fact]
    public void ToItemList_OfNoIDs_IsEmpty()
    {
        Assert.Empty(new List<Guid>().ToItemList(Map()));
    }

    [Fact]
    public void ToItemList_WithAnEmptyMap_IsEmpty()
    {
        Assert.Empty(new List<Guid> { Ida }.ToItemList(new Dictionary<Guid, MetadataItem>()));
    }

    [Fact]
    public void ItemMapOf_Artist_IsKeyedByID()
    {
        Dictionary<Guid, MetadataItem> map = Map();

        Assert.Equal(2, map.Count);
        Assert.Equal("A", map[Ida].Name);
        Assert.Equal("B", map[Idb].Name);
    }

    [Fact]
    public void ItemMapOf_Genre_IsKeyedByID()
    {
        FeatureMetadataListState state = new() { GenreList = [new() { ID = Ida, Name = "Rock", MediaFileCount = 1, TimeModified = DateTime.UtcNow }] };

        Assert.Equal("Rock", state.ItemMapOf(MetadataKindEnum.Genre)[Ida].Name);
    }
}
