using System.Text;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FrontendLyricsFlowTest
{
    private static (string FileName, byte[] Content) File(string fileName, string text) => (fileName, Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task UploadListGetAndDelete_WorkThroughTheRealClient()
    {
        await using ApiFactory factory = new();
        string email = $"{Guid.CreateVersion7()}@example.com";
        await new MediaApiClient(factory).SignUp(email);
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        LyricsService service = new(frontend.Api, frontend.Sync);

        List<ResponseLyricsUpload> uploaded = await service.Upload([File("Artist - Song.lrc", "[00:01.00]one\n[00:02.50]two"), File("blank.lrc", "  ")]);
        List<ResponseLyrics> list = await service.GetList();
        LyricsLineSet set = await service.Get(list.Single().ID);

        Assert.Equal([LyricsUploadOutcomeEnum.Created, LyricsUploadOutcomeEnum.Empty], uploaded.Select(x => x.Outcome));
        Assert.Equal(("Song", "Artist", true), (list.Single().Title, list.Single().Artist, list.Single().IsTimed));
        Assert.Equal(["one", "two"], set.LineList.Select(x => x.Text));
        Assert.Equal(1, set.CurrentIndexAt(TimeSpan.FromSeconds(3)));

        await service.Delete([list.Single().ID]);

        Assert.Empty(await service.GetList());
    }
}
