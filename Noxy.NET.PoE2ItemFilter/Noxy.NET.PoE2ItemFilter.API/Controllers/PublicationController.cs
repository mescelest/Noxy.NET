using System.ComponentModel;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Noxy.NET.PoE2ItemFilter.API.Configurations;
using Noxy.NET.PoE2ItemFilter.API.Models;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.API.Controllers;

// Publications are all that accounts share. Who asks comes from the token alone.
[Route("publications")]
[ApiController]
public class PublicationController(IPublicationStore store, IPackageCodec codec, IOptions<ConfigLibrary> config) : UserControllerBase
{
    private const int NameLengthLimit = 256;
    private const int ListLimit = 500;
    private const string MessageUnavailable = "This publication is not available.";

    [HttpPost]
    [RequestSizeLimit(32 * 1024 * 1024)]
    public async Task<ActionResult<PublicationInfo>> Publish(RequestPublicationPublish request, CancellationToken cancellationToken)
    {
        if (request.Name is not { } name || name.Length > NameLengthLimit || request.Json is not { } json) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "The publication is not complete.");

        PublicationPublish publish = new(request.PublicationID, request.BaseVersion, request.Kind, request.RootID, name, json);
        if (Encoding.UTF8.GetByteCount(publish.Json) > config.Value.MaxPackageBytes) return Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "This is too large to publish.");

        // The same check a subscriber's app does, so a bad package never gets stored.
        if (!codec.IsValid(publish.Json, publish.Kind, publish.RootID)) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "The package is not valid.");

        PublicationPublishResult result = await store.Publish(UserID, publish, cancellationToken);

        return result.Status switch
        {
            PublicationPublishStatusEnum.Published => result.Publication!,
            PublicationPublishStatusEnum.Stale => Problem(statusCode: StatusCodes.Status409Conflict, title: "This was published from another device. Sync and try again."),
            PublicationPublishStatusEnum.AlreadyPublished => Problem(statusCode: StatusCodes.Status409Conflict, title: "You have already published this."),
            PublicationPublishStatusEnum.NotFound => Problem(statusCode: StatusCodes.Status404NotFound, title: MessageUnavailable),
            PublicationPublishStatusEnum.NoPublisherName => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Choose a publisher name first."),
            PublicationPublishStatusEnum.RootChanged => Problem(statusCode: StatusCodes.Status400BadRequest, title: "A publication is always of the same item."),
            _ => throw new InvalidEnumArgumentException(nameof(result.Status), (int)result.Status, typeof(PublicationPublishStatusEnum))
        };
    }

    [HttpGet]
    public async Task<ActionResult<PublicationSearchResult>> Search(string? text, LibraryItemKindEnum? kind, bool mine, int page, CancellationToken cancellationToken)
    {
        // A link is nothing that is published, and a number is read as a kind even when it names none.
        bool isKind = kind is null || Enum.IsDefined(kind.Value) && kind != LibraryItemKindEnum.Link;
        if (!isKind || page < 0 || text?.Length > NameLengthLimit) return Problem(statusCode: StatusCodes.Status400BadRequest, title: "The search is not valid.");

        return await store.Search(UserID, new(text ?? string.Empty, kind, mine, page), cancellationToken);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PublicationInfo>> Get(Guid id, CancellationToken cancellationToken)
    {
        return await store.Read(UserID, id, cancellationToken) is { } info ? info : Problem(statusCode: StatusCodes.Status404NotFound, title: MessageUnavailable);
    }

    [HttpGet("{id:guid}/versions/{number:int}")]
    public async Task<ActionResult<PublicationVersion>> GetVersion(Guid id, int number, CancellationToken cancellationToken)
    {
        return await store.ReadVersion(UserID, id, number, cancellationToken) is { } version ? version : Problem(statusCode: StatusCodes.Status404NotFound, title: MessageUnavailable);
    }

    // Those of the list the caller may see. A POST, as the list can be longer than an address.
    [HttpPost("latest")]
    public async Task<ActionResult<List<PublicationInfo>>> GetLatest(Guid[] idList, CancellationToken cancellationToken)
    {
        if (idList.Length > ListLimit) return Problem(statusCode: StatusCodes.Status400BadRequest, title: $"Ask for at most {ListLimit} publications at a time.");

        return (await store.ReadList(UserID, idList, cancellationToken)).ToList();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Unpublish(Guid id, CancellationToken cancellationToken)
    {
        return await store.Unpublish(UserID, id, cancellationToken) ? NoContent() : Problem(statusCode: StatusCodes.Status404NotFound, title: MessageUnavailable);
    }
}
