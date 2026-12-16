using Microsoft.AspNetCore.Mvc;
using Noxy.NET.PoE2ItemFilter.API.Models;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.API.Controllers;

// The caller's own publisher name.
[Route("publisher")]
[ApiController]
public class PublisherController(IPublicationStore store) : UserControllerBase
{
    private const int NameLengthLimit = 50;

    [HttpGet]
    public async Task<ActionResult<ResponsePublisherName>> Get(CancellationToken cancellationToken)
    {
        return new ResponsePublisherName(await store.GetPublisherName(UserID, cancellationToken));
    }

    [HttpPut]
    public async Task<ActionResult> Put(RequestPublisherName request, CancellationToken cancellationToken)
    {
        string name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > NameLengthLimit) return Problem(statusCode: StatusCodes.Status400BadRequest, title: $"A publisher name is 1 to {NameLengthLimit} characters.");

        if (!await store.SetPublisherName(UserID, name, cancellationToken)) return Problem(statusCode: StatusCodes.Status409Conflict, title: "That publisher name is taken.");

        return NoContent();
    }
}
