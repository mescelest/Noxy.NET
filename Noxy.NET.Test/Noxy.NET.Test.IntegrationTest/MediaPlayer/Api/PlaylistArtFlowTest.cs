using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;
using SkiaSharp;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class PlaylistArtFlowTest
{
    private static byte[] Png()
    {
        using SKBitmap bitmap = new(40, 40);
        bitmap.Erase(SKColors.Teal);
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static async Task<HttpResponseMessage> Send(ApiFactory factory, string? token, HttpMethod method, string path, byte[]? body = null)
    {
        using HttpRequestMessage request = new(method, path);
        if (token is not null) request.Headers.Authorization = new("Bearer", token);
        if (body is not null) request.Content = new ByteArrayContent(body) { Headers = { ContentType = new("image/png") } };
        return await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<ResponsePlaylist> Create(MediaApiClient api, ApiAccount user)
    {
        return await (await api.CreatePlaylist(user.Token, """{"name":"Mix"}""")).ReadJson<ResponsePlaylist>();
    }

    [Fact]
    public async Task APicture_IsSet_Served_ListedAndRemoved()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponsePlaylist playlist = await Create(api, user);
        string path = $"/Playlist/{playlist.ID}/Art";
        Assert.Null(playlist.TimeArtModified);
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetPath(user.Token, path)).StatusCode);
        string listBefore = (await api.GetPlaylistLibrary(user.Token)).GetETag();

        ResponsePlaylist set = await (await Send(factory, user.Token, HttpMethod.Put, path, Png())).ReadJson<ResponsePlaylist>();

        Assert.NotNull(set.TimeArtModified);
        HttpResponseMessage picture = await api.GetPath(user.Token, path);
        Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
        Assert.Equal("image/jpeg", picture.Content.Headers.ContentType?.MediaType);
        HttpResponseMessage list = await api.GetPlaylistLibrary(user.Token);
        Assert.NotEqual(listBefore, list.GetETag());
        Assert.Equal(set.TimeArtModified, (await list.ReadJson<List<ResponsePlaylist>>()).Single().TimeArtModified);

        ResponsePlaylist removed = await (await Send(factory, user.Token, HttpMethod.Delete, path)).ReadJson<ResponsePlaylist>();

        Assert.Null(removed.TimeArtModified);
        Assert.Equal(HttpStatusCode.NotFound, (await api.GetPath(user.Token, path)).StatusCode);
    }

    [Fact]
    public async Task APicture_OfAnotherUser_OrNotAnImage_IsRefused()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ApiAccount other = await api.SignUp("b@example.com");
        ResponsePlaylist playlist = await Create(api, user);
        string path = $"/Playlist/{playlist.ID}/Art";

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(factory, user.Token, HttpMethod.Put, path, [1, 2, 3])).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(factory, other.Token, HttpMethod.Put, path, Png())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(factory, other.Token, HttpMethod.Delete, path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(factory, null, HttpMethod.Put, path, Png())).StatusCode);
    }

    [Fact]
    public async Task DeletingThePlaylist_DeletesThePictureFile()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponsePlaylist playlist = await Create(api, user);
        await Send(factory, user.Token, HttpMethod.Put, $"/Playlist/{playlist.ID}/Art", Png());
        IArtStorageService storage = factory.Services.GetRequiredService<IArtStorageService>();
        using (Stream? stream = storage.OpenArt(playlist.ID)) Assert.NotNull(stream);

        await api.DeletePlaylist(user.Token, playlist.ID);

        Assert.Null(storage.OpenArt(playlist.ID));
    }

    private static byte[] LargePng()
    {
        using SKBitmap bitmap = new(600, 400);
        bitmap.Erase(SKColors.Teal);
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    [Fact]
    public async Task GetArt_Small_Is192PxLong_HasItsOwnETag_AndAnUnknownResolutionIs400()
    {
        await using ApiFactory factory = new();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        ResponsePlaylist playlist = await Create(api, user);
        string path = $"/Playlist/{playlist.ID}/Art";
        await Send(factory, user.Token, HttpMethod.Put, path, LargePng());

        HttpResponseMessage full = await api.GetPath(user.Token, path);
        HttpResponseMessage small = await api.GetPath(user.Token, $"{path}?resolution=Small");

        Assert.Equal(HttpStatusCode.OK, small.StatusCode);
        Assert.NotEqual(full.GetETag(), small.GetETag());
        using SKBitmap bitmap = SKBitmap.Decode(await small.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        Assert.Equal(192, Math.Max(bitmap.Width, bitmap.Height));
        Assert.Equal(HttpStatusCode.BadRequest, (await api.GetPath(user.Token, $"{path}?resolution=Bogus")).StatusCode);
    }
}
