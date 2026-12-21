using Mediator;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Queries.Lyrics;
using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.API.Controllers;

[Route("Lyrics")]
[ApiController]
public class LyricsController(IMediator mediator) : UserControllerBase
{
    private const string IdRoute = "{id:guid}";
    private const long MultipartOverheadBytes = 1024 * 1024;
    private const long MaxRequestBytes = (long)ApiConstants.MaxLyricsFileCount * ApiConstants.MaxLyricsFileBytes + MultipartOverheadBytes;

    // Every set of lyrics of the user, without their text.
    [HttpGet]
    public async Task<ActionResult<List<ResponseLyrics>>> GetLyricsList(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryLyricsList(UserID), cancellationToken);
    }

    // The lines of one set of lyrics, for the viewer.
    [HttpGet(IdRoute)]
    public async Task<ActionResult<ResponseLyricsDetail>> GetLyrics(Guid id, CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryLyrics(UserID, id), cancellationToken);
    }

    // The lyrics as they are stored, text included: what the editor opens and an export is made from.
    [HttpGet($"{IdRoute}/Source")]
    public async Task<ActionResult<ResponseLyricsSource>> GetSource(Guid id, CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryLyricsSource(UserID, id), cancellationToken);
    }

    // Saves what the editor made: the fields and the whole text. A title, album and artist that other lyrics of the user have is a conflict, unless the request says those lyrics are to be replaced.
    [HttpPut(IdRoute)]
    public async Task<ActionResult<ResponseLyrics>> Update(Guid id, RequestUpdateLyrics request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(UserID, id), cancellationToken);
    }

    // The files go in the "files" field. A file the server cannot use is not an error: its result says what became of it. With replace=true lyrics that have the same title, album and artist are overwritten instead of refused.
    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<ActionResult<List<ResponseLyricsUpload>>> Upload([FromForm(Name = "files")] List<IFormFile> fileList, [FromQuery] bool replace, CancellationToken cancellationToken)
    {
        if (fileList.Count == 0) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Expected at least one file in the \"files\" field.");
        if (fileList.Count > ApiConstants.MaxLyricsFileCount) return Problem(statusCode: StatusCodes.Status400BadRequest, title: $"At most {ApiConstants.MaxLyricsFileCount} files can be sent at once.");
        if (fileList.Any(x => x.Length > ApiConstants.MaxLyricsFileBytes)) return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: $"A lyrics file can be at most {ApiConstants.MaxLyricsFileBytes / 1024} KB.");

        List<LyricsUploadFile> uploadList = [];
        foreach (IFormFile file in fileList)
        {
            // The size was checked above, so the file is read whole.
            await using Stream stream = file.OpenReadStream();
            using MemoryStream bytes = new();
            await stream.CopyToAsync(bytes, cancellationToken);
            uploadList.Add(new(file.FileName, LyricsFileText.Decode(bytes.ToArray())));
        }

        return await mediator.Send(new CommandLyricsUpload(UserID, uploadList, replace), cancellationToken);
    }

    // Matches for the terms from the online lyrics source, text included; at least a title or an artist is needed. The source being out of reach is a 503.
    [HttpGet("Lookup")]
    public async Task<ActionResult<List<ResponseLyricsLookup>>> Lookup([FromQuery] string? title, [FromQuery] string? artist, [FromQuery] string? album, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(artist)) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Expected a title or an artist to look for.");

        return await mediator.Send(new QueryLyricsLookup(UserID, title, artist, album), cancellationToken);
    }

    // Stores the text of a match the user picked from the lookup as lyrics of their own, and couples the song in the body. A key that other lyrics have is a conflict, unless the request says those lyrics are to be replaced.
    [HttpPost("Create")]
    public async Task<ActionResult<ResponseLyrics>> Create(RequestCreateLyrics request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(UserID), cancellationToken);
    }

    // What the server allows, for the dialog that couples songs.
    [HttpGet("Limits")]
    public async Task<ActionResult<ResponseLyricsLimits>> GetLimits(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryLyricsLimits(UserID), cancellationToken);
    }

    // Makes the songs in the body exactly the songs coupled to the lyrics: a song that had other lyrics is moved, a song that is not in the list is uncoupled.
    [HttpPut($"{IdRoute}/Songs")]
    public async Task<ActionResult<ResponseLyrics>> LinkSongs(Guid id, RequestLinkLyricsSongs request, CancellationToken cancellationToken)
    {
        return await mediator.Send(request.ToCommand(UserID, id), cancellationToken);
    }

    // A set of lyrics in the body, so one request can delete the selection. The songs stay.
    [HttpPost("Delete")]
    public async Task<ActionResult> Delete(RequestDeleteLyrics request, CancellationToken cancellationToken)
    {
        await mediator.Send(request.ToCommand(UserID), cancellationToken);

        return NoContent();
    }
}
