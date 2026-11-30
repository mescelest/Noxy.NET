using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FrontendExportFlowTest
{
    private static byte[] Song(string title)
    {
        return MediaFileFixture.CreateTaggedMp3(tag =>
        {
            tag.Title = title;
            tag.Performers = ["Band"];
            tag.Album = "Record";
        });
    }

    private static Dictionary<string, byte[]> ReadZip(byte[] bytes)
    {
        using ZipArchive archive = new(new MemoryStream(bytes));

        return archive.Entries.ToDictionary(x => x.FullName, x =>
        {
            using Stream stream = x.Open();
            using MemoryStream copy = new();
            stream.CopyTo(copy);

            return copy.ToArray();
        });
    }

    private static async Task<List<ResponseMediaFile>> UploadSongList(MediaApiClient api, ApiAccount user, params string[] titleList)
    {
        for (int index = 0; index < titleList.Length; index++)
        {
            Assert.Equal(HttpStatusCode.Accepted, (await api.Upload(user.Token, Song(titleList[index]), $"{index}.mp3", titleList[index])).StatusCode);
            await api.WaitForMediaFileList(user.Token, index + 1);
        }

        return await api.GetMediaFileList(user.Token);
    }

    private static async Task<List<Guid>> UploadLyricsList(MediaApiClient api, ApiAccount user, params (string FileName, string Text)[] fileList)
    {
        HttpResponseMessage response = await api.UploadLyrics(user.Token, [.. fileList.Select(x => (x.FileName, Encoding.UTF8.GetBytes(x.Text)))]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return [.. (await response.ReadJson<List<ResponseLyricsUpload>>()).Select(x => x.Lyrics!.ID)];
    }

    private static async Task SetPattern(FrontendClient frontend, string key, string pattern)
    {
        await frontend.SettingService.Update(key, JsonSerializer.SerializeToElement(pattern));
    }

    private static ExportService CreateService(FrontendClient frontend, FakeFileSaver saver)
    {
        return new(frontend.Api, saver, frontend.SettingService, frontend.Sync, frontend.Store);
    }

    [Fact]
    public async Task SeveralSongs_AreOneZip_InTheFoldersOfThePatternSetThroughTheRealSettings()
    {
        await using ApiFactory factory = new();
        string email = $"{Guid.CreateVersion7()}@example.com";
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp(email);
        List<ResponseMediaFile> songList = await UploadSongList(api, user, "One", "Two");
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        await frontend.Sync.SyncLibrary();
        await frontend.SettingService.SyncSettingList();
        await SetPattern(frontend, "SongExportPattern", "{artist}/{album}/{title}");
        FakeFileSaver saver = new();

        BulkResult result = await CreateService(frontend, saver).ExportSongList([.. songList.Select(x => x.ID)]);

        (string name, byte[] bytes) = Assert.Single(saver.SavedList);
        Assert.Equal("Songs.zip", name);
        Dictionary<string, byte[]> entryMap = ReadZip(bytes);
        Assert.Equal(["Band/Record/One.mp3", "Band/Record/Two.mp3"], entryMap.Keys.Order());
        Assert.All(entryMap.Values, x => Assert.NotEmpty(x));
        Assert.Equal(2, result.SucceededCount);
        Assert.Empty(result.FailedIDList);
    }

    [Fact]
    public async Task OneSong_IsSavedAsASingleFile_NamedByTheDefaultPattern()
    {
        await using ApiFactory factory = new();
        string email = $"{Guid.CreateVersion7()}@example.com";
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp(email);
        List<ResponseMediaFile> songList = await UploadSongList(api, user, "Only");
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        await frontend.Sync.SyncLibrary();
        await frontend.SettingService.SyncSettingList();
        FakeFileSaver saver = new();

        await CreateService(frontend, saver).ExportSongList([songList.Single().ID]);

        (string name, byte[] bytes) = Assert.Single(saver.SavedList);
        Assert.Equal("Only.mp3", name);
        Assert.NotEmpty(bytes);
    }

    [Fact]
    public async Task SeveralLyrics_AreOneZip_WithHeadersAdded_AndOneLyricsIsASingleFile()
    {
        await using ApiFactory factory = new();
        string email = $"{Guid.CreateVersion7()}@example.com";
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp(email);
        List<Guid> idList = await UploadLyricsList(api, user, ("Artist - First.lrc", "[00:01.00]one"), ("Artist - Second.txt", "just words"));
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        await frontend.SettingService.SyncSettingList();
        FakeFileSaver saver = new();
        ExportService service = CreateService(frontend, saver);

        BulkResult all = await service.ExportLyricsList(idList);
        BulkResult one = await service.ExportLyricsList([idList[0]]);

        Assert.Equal(2, all.SucceededCount);
        Dictionary<string, byte[]> entryMap = ReadZip(saver.SavedList[0].Bytes);
        Assert.Equal(["Artist - First.lrc", "Artist - Second.txt"], entryMap.Keys.Order());
        Assert.Equal("[ti:First]\n[ar:Artist]\n[00:01.00]one", Encoding.UTF8.GetString(entryMap["Artist - First.lrc"]));
        Assert.Equal(1, one.SucceededCount);
        Assert.Equal("Artist - First.lrc", saver.SavedList[1].Name);
        Assert.Equal("[ti:First]\n[ar:Artist]\n[00:01.00]one", Encoding.UTF8.GetString(saver.SavedList[1].Bytes));
    }

    [Fact]
    public async Task ALyricsThatIsGone_IsSkippedAndCounted_TheRestAreZipped()
    {
        await using ApiFactory factory = new();
        string email = $"{Guid.CreateVersion7()}@example.com";
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp(email);
        List<Guid> idList = await UploadLyricsList(api, user, ("Artist - First.lrc", "[00:01.00]one"));
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        await frontend.SettingService.SyncSettingList();
        FakeFileSaver saver = new();
        Guid gone = Guid.CreateVersion7();

        BulkResult result = await CreateService(frontend, saver).ExportLyricsList([gone, idList[0]]);

        Assert.Equal(1, result.SucceededCount);
        Assert.Equal([gone], result.FailedIDList);
        Assert.Equal(["Artist - First.lrc"], ReadZip(Assert.Single(saver.SavedList).Bytes).Keys);
    }
}
