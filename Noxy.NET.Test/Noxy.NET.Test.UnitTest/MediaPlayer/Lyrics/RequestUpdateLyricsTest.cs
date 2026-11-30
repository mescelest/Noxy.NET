using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class RequestUpdateLyricsTest
{
    private static bool IsValid(RequestUpdateLyrics request)
    {
        return Validator.TryValidateObject(request, new(request), [], true);
    }

    private static RequestUpdateLyrics Valid() => new() { Title = "Song", Artist = "Artist", Album = "Album", Text = "[00:01.00]x" };

    [Fact]
    public void AValidRequest_IsValid()
    {
        Assert.True(IsValid(Valid()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ABlankTitle_IsInvalid(string title)
    {
        RequestUpdateLyrics request = Valid();
        request.Title = title;

        Assert.False(IsValid(request));
    }

    [Fact]
    public void ATitleOrNameAboveTheLimit_IsInvalid()
    {
        RequestUpdateLyrics tooLongTitle = Valid();
        tooLongTitle.Title = new('x', 256);
        RequestUpdateLyrics tooLongArtist = Valid();
        tooLongArtist.Artist = new('x', 256);
        RequestUpdateLyrics tooLongAlbum = Valid();
        tooLongAlbum.Album = new('x', 256);

        Assert.False(IsValid(tooLongTitle));
        Assert.False(IsValid(tooLongArtist));
        Assert.False(IsValid(tooLongAlbum));
    }

    [Fact]
    public void TheTextMayBeEmpty_ButNotAbove512KB()
    {
        RequestUpdateLyrics empty = Valid();
        empty.Text = string.Empty;
        RequestUpdateLyrics atTheLimit = Valid();
        atTheLimit.Text = new('x', 512 * 1024);
        RequestUpdateLyrics tooLong = Valid();
        tooLong.Text = new('x', 512 * 1024 + 1);

        Assert.True(IsValid(empty));
        Assert.True(IsValid(atTheLimit));
        Assert.False(IsValid(tooLong));
    }

    [Fact]
    public void ToCommand_CarriesEveryField()
    {
        Guid userID = Guid.CreateVersion7();
        Guid id = Guid.CreateVersion7();
        RequestUpdateLyrics request = Valid();
        request.ReplaceExisting = true;

        var command = request.ToCommand(userID, id);

        Assert.Equal((userID, id, "Song", "Artist", "Album", "[00:01.00]x", true), (command.UserID, command.ID, command.Title, command.Artist, command.Album, command.Text, command.ReplaceExisting));
    }
}
