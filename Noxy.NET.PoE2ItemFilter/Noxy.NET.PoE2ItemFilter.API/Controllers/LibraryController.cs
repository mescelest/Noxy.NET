using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Noxy.NET.PoE2ItemFilter.API.Configurations;
using Noxy.NET.PoE2ItemFilter.API.Models;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.PoE2ItemFilter.API.Controllers;

// Whose library it is comes from the token alone, never from the request.
[Route("library")]
[ApiController]
public class LibraryController(IServerLibraryStore store, LibraryItemCodec codec, IOptions<ConfigLibrary> config) : UserControllerBase
{
    [HttpGet]
    public async Task<ActionResult<LibrarySnapshot>> Get(CancellationToken cancellationToken)
    {
        return await store.Read(UserID, 0, cancellationToken);
    }

    [HttpGet("changes")]
    public async Task<ActionResult<LibrarySnapshot>> GetChanges([FromQuery] long since, CancellationToken cancellationToken)
    {
        return await store.Read(UserID, since, cancellationToken);
    }

    [HttpPut]
    [RequestSizeLimit(32 * 1024 * 1024)]
    public async Task<ActionResult<PushResult>> Put(RequestLibraryPush request, CancellationToken cancellationToken)
    {
        if (request.ChangeList is null || request.ChangeList.Contains(null)) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "The changes are missing.");

        LibraryPush push = new(request.BaseRevision, [.. request.ChangeList.OfType<LibraryItem>()]);
        if (push.ChangeList.Count > config.Value.MaxItemsPerPush || push.ChangeList.Any(IsTooBig))
        {
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "The push is too large.");
        }

        // The same check the client's own reading does, so a bad item never gets stored.
        if (!push.ChangeList.All(codec.IsValid)) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "An item is not valid.");

        PushResult result = await store.Push(UserID, push.BaseRevision, push.ChangeList, cancellationToken);

        return result.IsAccepted ? result : Conflict(result);
    }

    private bool IsTooBig(LibraryItem item)
    {
        return item.Json is not null && Encoding.UTF8.GetByteCount(item.Json) > config.Value.MaxItemBytes;
    }
}
