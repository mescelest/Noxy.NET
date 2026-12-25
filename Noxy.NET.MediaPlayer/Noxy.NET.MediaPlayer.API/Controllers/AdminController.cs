using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.MediaPlayer.API.Authorization;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Application.Requests.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.API.Controllers;

[Route("[controller]")]
[ApiController]
public class AdminController(IMediator mediator) : UserControllerBase
{
    // Any signed-in user can ask, since the app uses it to decide whether to offer suggestions.
    [HttpGet("GenreSuggestions")]
    public async Task<ActionResult<ResponseGenreSuggestionStatus>> GetGenreSuggestionStatus(CancellationToken cancellationToken)
    {
        return await mediator.Send(new QueryGenreSuggestionStatus(), cancellationToken);
    }

    [Authorize(Policy = PolicyNames.Administrator)]
    [HttpPut("GenreSuggestions")]
    public async Task<ActionResult> SetGenreSuggestions(RequestGenreSuggestionSet request, CancellationToken cancellationToken)
    {
        await mediator.Send(request.ToCommand(), cancellationToken);

        return NoContent();
    }
}
