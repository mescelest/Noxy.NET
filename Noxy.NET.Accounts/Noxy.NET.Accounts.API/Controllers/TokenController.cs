using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Noxy.NET.Accounts.API.Controllers;

// A service asks here. It proves itself with its secret; the token in the request is the one it asks about, so it must not decide whether the request is let in.
[AllowAnonymous]
[Route("apps/{app}/Token")]
[ApiController]
public class TokenController(AppCatalog catalog, TokenIssuer issuer, AccessService serviceAccess, IDbContextFactory<AccountsContext> factory) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResponseTokenCheck>> Check(string app, [FromHeader(Name = AppSecret.Header)] string? secret, CancellationToken cancellationToken)
    {
        if (!AppSecret.Matches(catalog.Find(app)!, secret)) return Unauthorized();

        string? token = AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out AuthenticationHeaderValue? header) ? header.Parameter : null;
        if (await issuer.Read(token, app) is not { } userID) return new ResponseTokenCheck();

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        if (!await context.User.AnyAsync(x => x.ID == userID && !x.IsBanned, cancellationToken)) return new ResponseTokenCheck();

        ResponseAccess access = await serviceAccess.Resolve(userID, app, cancellationToken);

        return new ResponseTokenCheck { IsValid = true, UserID = userID, Email = access.Email, HasAccess = access.HasAccess, Rights = access.Rights, IsAdministrator = access.IsAdministrator };
    }
}
