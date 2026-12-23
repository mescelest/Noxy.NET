using System.Text.Json;
using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Application.Requests.Media;
using Noxy.NET.MediaPlayer.Application.Requests.Metadata;
using Noxy.NET.MediaPlayer.Application.Requests.Playlist;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Domain.Responses.Setting;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Every call goes to the saved server address with the signed-in user's access token, and throws ServerAddressMissingException when no address is saved. A response that is not a success (other than 304 on the reads) throws ApiException with the server's status and title; a network failure propagates as HttpRequestException.
public interface IApiClient : IListSource<ResponseSetting>, IListSource<ResponseArtist>, IListSource<ResponseAlbum>, IListSource<ResponseGenre>
{
    // With an ETag the server answers 304 when nothing changed: the response then has no value.
    Task<ApiResponse<List<ResponseMediaFile>>> GetLibrary(string? eTag);

    Task<ApiResponse<List<ResponsePlaylist>>> GetPlaylistList(string? eTag);

    Task<ApiResponse<ResponsePlaylistDetail>> GetPlaylistDetail(Guid id, string? eTag);

    // The media file's bytes, streamed: the body is not read until the caller reads Content. With rangeStart the server is asked for the bytes from there on, and with ifRange (the ETag of the bytes already held) it answers 206 only when the file is still that one, else 200 with the whole file. The caller disposes the response.
    Task<ApiFileResponse> GetFile(Guid id, long? rangeStart, string? ifRange);

    // The tagged copy the server builds (GET /Media/{id}/Download), streamed like GetFile and without a range. The caller disposes the response.
    Task<ApiFileResponse> GetTaggedFile(Guid id);

    // The user's settings, each with its value as the JSON the server sent. Same ETag rules as the library.
    Task<ApiResponse<List<ResponseSetting>>> GetSettingList(string? eTag);
    Task<ApiResponse<List<ResponseSetting>>> IListSource<ResponseSetting>.Fetch(string? eTag) => GetSettingList(eTag);

    // Writes one setting and returns it as the server stored it. The value is the JSON of a boolean, an integer or an enum member name.
    Task<ResponseSetting> UpdateSetting(string key, JsonElement value);

    Task<ApiResponse<List<ResponseArtist>>> GetArtistList(string? eTag);
    Task<ApiResponse<List<ResponseArtist>>> IListSource<ResponseArtist>.Fetch(string? eTag) => GetArtistList(eTag);

    Task<ApiResponse<List<ResponseAlbum>>> GetAlbumList(string? eTag);
    Task<ApiResponse<List<ResponseAlbum>>> IListSource<ResponseAlbum>.Fetch(string? eTag) => GetAlbumList(eTag);

    // The album's picture at the size asked for (the small one comes from `?resolution=Small`; a server that does not know it sends the full one), or null when the album has none (404).
    Task<byte[]?> GetAlbumArt(Guid id, ArtResolutionEnum resolution);

    Task<ApiResponse<List<ResponseGenre>>> GetGenreList(string? eTag);
    Task<ApiResponse<List<ResponseGenre>>> IListSource<ResponseGenre>.Fetch(string? eTag) => GetGenreList(eTag);

    // Tells the server a playlist started playing. The server answers 204.
    Task MarkPlaylistPlayed(Guid id);

    Task<ResponsePlaylist> CreatePlaylist(RequestCreatePlaylist request);

    Task<ResponsePlaylist> UpdatePlaylist(Guid id, RequestUpdatePlaylist request);

    Task DeletePlaylist(Guid id);

    // Changes the tags of a media file (PATCH /Media/{id}); only the fields that were set change, and the answer is the media file as it is now. The server pushes the change to every device.
    Task<ResponseMediaFile> UpdateMedia(Guid id, RequestUpdateMedia request);

    // GET /Media/{id}/PlaylistList: the playlists that hold the song, with their entry counts.
    Task<List<ResponsePlaylist>> GetMediaPlaylistList(Guid id);

    // Deletes the media file from the library (DELETE /Media/{id}, 204). The server pushes the change to every device.
    Task DeleteMedia(Guid id);

    // Sends one file to the library (POST /Media, multipart) and returns the job the server made for it; the result of the job comes later on the hub. The content is opened again when the send has to be tried a second time. A request has no time limit of its own here, since a file can take longer than a normal call.
    Task<ResponseUploadAccepted> UploadMedia(string fileName, string? contentType, Func<Stream> openContent, CancellationToken cancellationToken = default);

    // The user's lyrics without their text (GET /Lyrics).
    Task<List<ResponseLyrics>> GetLyricsList();

    // The lines of one set of lyrics (GET /Lyrics/{id}); a 404 for lyrics that are gone or not the user's.
    Task<ResponseLyricsDetail> GetLyrics(Guid id);

    // Sends lyrics files (POST /Lyrics, multipart, field "files"); the answer says per file what became of it. With replace, lyrics that have the same title, album and artist are overwritten instead of refused.
    Task<List<ResponseLyricsUpload>> UploadLyrics(List<(string FileName, byte[] Content)> fileList, bool replace);

    // Makes the songs the exact set coupled to the lyrics (PUT /Lyrics/{id}/Songs); the answer is the lyrics with their new song count. A 400 when the list is above the limit of the server.
    Task<ResponseLyrics> SetLyricsSongList(Guid id, List<Guid> mediaFileIDList);

    // The lyrics as they are stored, text included (GET /Lyrics/{id}/Source).
    Task<ResponseLyricsSource> GetLyricsSource(Guid id);

    // Saves the editor's lyrics (PUT /Lyrics/{id}). A 409 when other lyrics have the title, album and artist, unless the request says to replace them.
    Task<ResponseLyrics> UpdateLyrics(Guid id, RequestUpdateLyrics request);

    // The matches of the online lyrics source for the terms, text included (GET /Lyrics/Lookup); a blank term is left out. A 503 when the source cannot be reached, a 400 when there is neither a title nor an artist.
    Task<List<ResponseLyricsLookup>> LookUpLyrics(string? title, string? artist, string? album);

    // Stores the text of a match as lyrics of the user (POST /Lyrics/Create). A 409 when other lyrics have the key these make, unless the request says to replace them.
    Task<ResponseLyrics> CreateLyrics(RequestCreateLyrics request);

    // What the server allows (GET /Lyrics/Limits).
    Task<ResponseLyricsLimits> GetLyricsLimits();

    // Deletes a set of lyrics (POST /Lyrics/Delete, 204). The songs stay.
    Task DeleteLyrics(List<Guid> idList);

    Task<ResponsePlaylistDetail> AddPlaylistEntryList(Guid id, RequestAddPlaylistEntry request);

    Task<ResponsePlaylistDetail> RemovePlaylistEntryList(Guid id, RequestRemovePlaylistEntry request);

    Task<ResponsePlaylistDetail> MovePlaylistEntry(Guid id, Guid entryID, RequestMovePlaylistEntry request);

    // PUT /Playlist/{id}/Position; the answer is all the user's playlists in their new order.
    Task<List<ResponsePlaylist>> MovePlaylist(Guid id, RequestMovePlaylist request);

    // The writes of the three metadata kinds. Each answer is the item as it is now, and the server pushes the change to every device. A Delete answers 204. Add and Remove take at most 1000 media files; on an album, Add replaces its album.
    // PUT /Album/{id}/Art: the picture becomes the album's (any image the server can read, at most 10 MB); every device is told by the hub. A refusal is thrown (ApiException).
    Task SetAlbumArt(Guid id, byte[] picture, string contentType);

    // GET, PUT and DELETE /Playlist/{id}/Art. The writes answer with the playlist as it now is.
    Task<byte[]?> GetPlaylistArt(Guid id, ArtResolutionEnum resolution);

    Task<ResponsePlaylist> SetPlaylistArt(Guid id, byte[] picture, string contentType);

    Task<ResponsePlaylist> RemovePlaylistArt(Guid id);

    // POST /{kind}/{id}/Merge: every media file of the item goes to the target and the item is removed; the target keeps its own name and artists. The answer is the target as it is now.
    Task<ResponseArtist> MergeArtist(Guid id, RequestMergeItem request);

    Task<ResponseAlbum> MergeAlbum(Guid id, RequestMergeItem request);

    Task<ResponseGenre> MergeGenre(Guid id, RequestMergeItem request);

    Task<ResponseArtist> CreateArtist(RequestCreateArtist request);

    Task<ResponseArtist> UpdateArtist(Guid id, RequestUpdateArtist request);

    // PUT /Artist/{id}/Weight: where the artist stands in the list of a song (0 to 1000, higher first). The answer is the artist as it is now; the server pushes it, and the files that carry it, to every device.
    Task<ResponseArtist> SetArtistWeight(Guid id, RequestSetArtistWeight request);

    Task DeleteArtist(Guid id);

    Task<ResponseArtist> AddArtistMediaFileList(Guid id, RequestAddMediaFileList request);

    Task<ResponseArtist> RemoveArtistMediaFileList(Guid id, RequestRemoveMediaFileList request);

    Task<ResponseAlbum> CreateAlbum(RequestCreateAlbum request);

    Task<ResponseAlbum> UpdateAlbum(Guid id, RequestUpdateAlbum request);

    Task DeleteAlbum(Guid id);

    Task<ResponseAlbum> AddAlbumMediaFileList(Guid id, RequestAddMediaFileList request);

    Task<ResponseAlbum> RemoveAlbumMediaFileList(Guid id, RequestRemoveMediaFileList request);

    Task<ResponseGenre> CreateGenre(RequestCreateGenre request);

    Task<ResponseGenre> UpdateGenre(Guid id, RequestUpdateGenre request);

    Task<ResponseGenre> SetGenreWeight(Guid id, RequestSetGenreWeight request);

    Task DeleteGenre(Guid id);

    Task<ResponseGenre> AddGenreMediaFileList(Guid id, RequestAddMediaFileList request);

    Task<ResponseGenre> RemoveGenreMediaFileList(Guid id, RequestRemoveMediaFileList request);

    #region -- Admin --

    // Whether genre suggestions can be and are turned on (GET /Admin/GenreSuggestions); any signed-in user can ask.
    Task<ResponseGenreSuggestionStatus> GetGenreSuggestionStatus();

    // Administrators only.
    Task SetGenreSuggestions(bool isEnabled);

    // The genre names the server finds for the song (GET /Media/{id}/GenreSuggestionList).
    Task<List<string>> GetGenreSuggestionList(Guid mediaFileID);

    // What the signed-in user may do (GET /Admin/Rights/Mine); any signed-in user can ask.
    Task<ResponseMyRights> GetMyRights();

    // The expiry choices and the preselected one (GET /Admin/Invites/Options).
    Task<ResponseInviteOptions> GetInviteOptions();

    Task<List<ResponseInvite>> GetInviteList();

    // The answer holds the code, which is never shown again (POST /Admin/Invites).
    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    Task RevokeInvite(Guid id);

    Task<List<ResponseUser>> GetUserList();

    // PUT /Admin/Users/{id}/Role; a null role takes the role away.
    Task SetUserRole(Guid userID, Guid? roleID);

    Task<List<ResponseRole>> GetRoleList();

    Task<ResponseRole> CreateRole(string name, RightEnum rights);

    Task<ResponseRole> UpdateRole(Guid id, string name, RightEnum rights);

    Task DeleteRole(Guid id);

    // Null when no default role is set.
    Task<Guid?> GetDefaultRole();

    Task SetDefaultRole(Guid? roleID);

    // Administrator only.
    Task SetRegistrationMode(RegistrationModeEnum mode);

    Task SoftRemoveUser(Guid id);

    Task RestoreUser(Guid id);

    Task HardRemoveUser(Guid id);

    #endregion -- Admin --
}
