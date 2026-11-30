using System.ComponentModel;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class MetadataRouteTest
{
    [Theory]
    [InlineData(MetadataKindEnum.Artist, "artist")]
    [InlineData(MetadataKindEnum.Album, "album")]
    [InlineData(MetadataKindEnum.Genre, "genre")]
    public void ToRoute_IsTheKindNameInLowerCase_AndTheID(MetadataKindEnum kind, string name)
    {
        Guid id = Guid.NewGuid();

        Assert.Equal($"{name}/{id}", kind.ToRoute(id));
    }

    [Fact]
    public void ToRoute_OfAnUndefinedKind_Throws()
    {
        Assert.Throws<InvalidEnumArgumentException>(() => ((MetadataKindEnum)99).ToRoute(Guid.NewGuid()));
    }
}
