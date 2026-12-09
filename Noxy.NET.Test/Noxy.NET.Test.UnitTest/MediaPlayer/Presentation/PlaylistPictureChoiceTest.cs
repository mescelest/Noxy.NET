using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlaylistPictureChoiceTest
{
    private static readonly PickedPicture Picture = new([1, 2, 3], "image/png");

    [Fact]
    public void APickedPicture_IsAChange_AndIsPreviewed()
    {
        PlaylistPictureChoice choice = PlaylistPictureChoice.Of(Picture);

        Assert.True(choice.IsChange(false));
        Assert.Equal("data:image/png;base64,AQID", choice.PreviewUri);
        Assert.True(choice.ShowsPicture(false));
    }

    [Fact]
    public void Removing_IsAChange_OnlyWhenThereIsAPicture()
    {
        Assert.True(PlaylistPictureChoice.Removed.IsChange(true));
        Assert.False(PlaylistPictureChoice.Removed.IsChange(false));
        Assert.False(PlaylistPictureChoice.Removed.ShowsPicture(true));
    }

    [Fact]
    public void Keeping_ChangesNothing()
    {
        Assert.False(PlaylistPictureChoice.Keep.IsChange(true));
        Assert.True(PlaylistPictureChoice.Keep.ShowsPicture(true));
        Assert.Null(PlaylistPictureChoice.Keep.PreviewUri);
    }
}
