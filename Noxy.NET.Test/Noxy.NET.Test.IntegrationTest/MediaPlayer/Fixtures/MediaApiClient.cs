using System.Buffers.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Net.Http.Headers;
using Noxy.NET.MediaPlayer.Application;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.Test.Accounts;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;
using EntityTagHeaderValue = System.Net.Http.Headers.EntityTagHeaderValue;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public sealed class MediaApiClient(ApiFactory factory)
{
    private const string LyricsPath = "/Lyrics";
    private const string PlaylistListPath = "/Playlist";
    private const string PlaylistPath = "/Playlist";
    private const string EntryListSegment = "EntryList";
    private const string EntrySegment = "Entry";

    private readonly HttpClient _client = factory.CreateClient();

    public static byte[] Mp3(int length = 1000)
    {
        byte[] bytes = new byte[length];
        "ID3"u8.CopyTo(bytes);
        for (int i = 3; i < length; i++)
        {
            bytes[i] = (byte)(i * 31);
        }

        return bytes;
    }

    // An account on the login server, which the media server has seen once: only then is there a row to own things with.
    public async Task<ApiAccount> SignUp(string email)
    {
        (HttpClient signedUp, ResponseAuthentication authentication) = await factory.Accounts.SignUp(ApiFactory.App, email);
        signedUp.Dispose();
        HttpResponseMessage response = await GetPath(authentication.AccessToken, "/Admin/GenreSuggestions");
        response.EnsureSuccessStatusCode();

        return new(authentication.AccessToken, ReadSubject(authentication.AccessToken));
    }

    // A new account (its email is unique), with the email back so that a frontend can sign in as it.
    public async Task<(ApiAccount Account, string Email)> CreateAccount()
    {
        string email = $"{Guid.CreateVersion7()}@example.com";

        return (await SignUp(email), email);
    }

    // Uploads one media file with bytes of its own and waits until the server has it. Returns what the server holds for it.
    public async Task<ResponseMediaFile> UploadAndWait(ApiAccount account, string title)
    {
        int before = (await GetMediaFileList(account.Token)).Count;
        HttpResponseMessage response = await Upload(account.Token, Mp3(3000 + before), title: title);
        response.EnsureSuccessStatusCode();

        return (await WaitForMediaFileList(account.Token, before + 1)).Single(x => x.Title == title);
    }

    // The title field goes first, because the server reads the body as a stream.
    public async Task<HttpResponseMessage> Upload(string? token, byte[] content, string fileName = "media.mp3", string? title = null)
    {
        return await Send(token, new ByteArrayContent(content), fileName, title);
    }

    private async Task<HttpResponseMessage> Send(string? token, HttpContent file, string fileName, string? title)
    {
        using MultipartFormDataContent form = [];
        if (title is not null) form.Add(new StringContent(title), ApplicationConstants.TitleField);
        form.Add(file, ApplicationConstants.FileField, fileName);

        using HttpRequestMessage request = new(HttpMethod.Post, "/Media");
        request.Content = form;
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // A well-formed multipart request that has a title but no file.
    public async Task<HttpResponseMessage> UploadWithoutFile(string? token, string title)
    {
        using MultipartFormDataContent form = [];
        form.Add(new StringContent(title), ApplicationConstants.TitleField);

        using HttpRequestMessage request = new(HttpMethod.Post, "/Media");
        request.Content = form;
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<List<ResponseMediaFile>> GetMediaFileList(string token)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "/Media");
        Authorize(request, token);
        HttpResponseMessage response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.ReadJson<List<ResponseMediaFile>>();
    }

    // Waits for the worker to finish the uploads, since an upload is only accepted when the request returns.
    public async Task<List<ResponseMediaFile>> WaitForMediaFileList(string token, int count)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            List<ResponseMediaFile> list = await GetMediaFileList(token);
            if (list.Count >= count) return list;

            Assert.True(DateTime.UtcNow < deadline, "The library did not fill up in time.");
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }
    }

    public async Task<HttpResponseMessage> GetLibrary(string? token, string? ifNoneMatch = null, string? acceptEncoding = null)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "/Media/Library");
        Authorize(request, token);
        if (ifNoneMatch is not null) request.Headers.TryAddWithoutValidation(HeaderNames.IfNoneMatch, ifNoneMatch);
        if (acceptEncoding is not null) request.Headers.TryAddWithoutValidation(HeaderNames.AcceptEncoding, acceptEncoding);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> Patch(string? token, Guid id, string json)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"/Media/{id}");
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> Delete(string? token, Guid id)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"/Media/{id}");
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // Any request with an optional JSON body.
    public async Task<HttpResponseMessage> SendJson(string? token, HttpMethod method, string path, string? json = null)
    {
        using HttpRequestMessage request = new(method, path);
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> Download(string token, Guid id, string? ifNoneMatch = null, string? ifRangeETag = null, long? rangeFrom = null, long? rangeTo = null)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"/Media/{id}/File");
        Authorize(request, token);
        if (ifNoneMatch is not null) request.Headers.TryAddWithoutValidation(HeaderNames.IfNoneMatch, ifNoneMatch);
        if (ifRangeETag is not null) request.Headers.IfRange = new(new EntityTagHeaderValue(ifRangeETag));
        if (rangeFrom is not null) request.Headers.Range = new(rangeFrom, rangeTo);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> DownloadTagged(string token, Guid id, long? rangeFrom = null, long? rangeTo = null)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"/Media/{id}/Download");
        Authorize(request, token);
        if (rangeFrom is not null) request.Headers.Range = new(rangeFrom, rangeTo);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> GetPath(string? token, string path)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, path);
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> GetPlaylistLibrary(string? token, string? ifNoneMatch = null, string? acceptEncoding = null)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, PlaylistListPath);
        Authorize(request, token);
        if (ifNoneMatch is not null) request.Headers.TryAddWithoutValidation(HeaderNames.IfNoneMatch, ifNoneMatch);
        if (acceptEncoding is not null) request.Headers.TryAddWithoutValidation(HeaderNames.AcceptEncoding, acceptEncoding);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> GetPlaylist(string? token, Guid id, string? ifNoneMatch = null)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"{PlaylistPath}/{id}");
        Authorize(request, token);
        if (ifNoneMatch is not null) request.Headers.TryAddWithoutValidation(HeaderNames.IfNoneMatch, ifNoneMatch);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> CreatePlaylist(string? token, string json)
    {
        return SendJson(HttpMethod.Post, PlaylistPath, token, json);
    }

    public Task<HttpResponseMessage> PatchPlaylist(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Patch, $"{PlaylistPath}/{id}", token, json);
    }

    public async Task<HttpResponseMessage> DeletePlaylist(string? token, Guid id)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"{PlaylistPath}/{id}");
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> AddPlaylistEntryList(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Post, $"{PlaylistPath}/{id}/{EntryListSegment}", token, json);
    }

    public Task<HttpResponseMessage> RemovePlaylistEntryList(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Post, $"{PlaylistPath}/{id}/{EntryListSegment}/Remove", token, json);
    }

    public Task<HttpResponseMessage> MovePlaylist(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Put, $"{PlaylistPath}/{id}/Position", token, json);
    }

    public Task<HttpResponseMessage> MovePlaylistEntry(string? token, Guid id, Guid entryID, string json)
    {
        return SendJson(HttpMethod.Put, $"{PlaylistPath}/{id}/{EntrySegment}/{entryID}/Position", token, json);
    }

    public Task<HttpResponseMessage> GetLyricsList(string? token)
    {
        return GetPath(token, LyricsPath);
    }

    public Task<HttpResponseMessage> GetLyrics(string? token, Guid id)
    {
        return GetPath(token, $"{LyricsPath}/{id}");
    }

    // Every file goes in the "files" field, as the lyrics page sends them.
    public Task<HttpResponseMessage> UploadLyrics(string? token, params (string FileName, byte[] Content)[] fileList)
    {
        return SendLyrics(token, false, fileList);
    }

    // The same with the replace flag: lyrics with the same key are overwritten instead of refused.
    public Task<HttpResponseMessage> UploadLyricsReplacing(string? token, params (string FileName, byte[] Content)[] fileList)
    {
        return SendLyrics(token, true, fileList);
    }

    private async Task<HttpResponseMessage> SendLyrics(string? token, bool replace, (string FileName, byte[] Content)[] fileList)
    {
        using MultipartFormDataContent form = [];
        foreach ((string fileName, byte[] content) in fileList) form.Add(new ByteArrayContent(content), "files", fileName);

        using HttpRequestMessage request = new(HttpMethod.Post, replace ? $"{LyricsPath}?replace=true" : LyricsPath);
        request.Content = form;
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> LinkLyricsSongs(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Put, $"{LyricsPath}/{id}/Songs", token, json);
    }

    public Task<HttpResponseMessage> GetLyricsSource(string? token, Guid id)
    {
        return GetPath(token, $"{LyricsPath}/{id}/Source");
    }

    public Task<HttpResponseMessage> UpdateLyrics(string? token, Guid id, string json)
    {
        return SendJson(HttpMethod.Put, $"{LyricsPath}/{id}", token, json);
    }

    public Task<HttpResponseMessage> GetLyricsLimits(string? token)
    {
        return GetPath(token, $"{LyricsPath}/Limits");
    }

    public Task<HttpResponseMessage> DeleteLyrics(string? token, string json)
    {
        return SendJson(HttpMethod.Post, $"{LyricsPath}/Delete", token, json);
    }

    private async Task<HttpResponseMessage> SendJson(HttpMethod method, string path, string? token, string json)
    {
        using HttpRequestMessage request = new(method, path);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        Authorize(request, token);
        return await _client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static void Authorize(HttpRequestMessage request, string? token)
    {
        if (token is not null) request.Headers.Authorization = new(JwtBearerDefaults.AuthenticationScheme, token);
    }

    public static Guid ReadSubject(string token)
    {
        string payload = token.Split('.')[1];
        using JsonDocument document = JsonDocument.Parse(Base64Url.DecodeFromChars(payload));

        return document.RootElement.GetProperty(JwtRegisteredClaimNames.Sub).GetGuid();
    }
}
