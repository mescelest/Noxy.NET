using Microsoft.EntityFrameworkCore.Storage;
using MimeKit;

namespace Noxy.NET.Accounts.API.Services;

public class InviteService(
    IDbContextFactory<AccountsContext> factory,
    AppCatalog catalog,
    AccessService serviceAccess,
    MembershipService serviceMembership,
    SignUpService serviceSignUp,
    IInviteCodeService serviceInviteCode,
    IMailSender senderMail,
    IOptionsMonitor<ConfigRegistration> configRegistration,
    TimeProvider time)
{
    public async Task<ResponseInviteCreated> Create(string appKey, Guid callerID, RequestInviteCreate request, CancellationToken cancellationToken)
    {
        ResponseAccess caller = await RequireInviter(appKey, callerID, cancellationToken);
        if (!configRegistration.CurrentValue.IsInviteExpiryAllowed(request.ExpiryMinutes)) throw new InvalidInviteExpiryException();

        ConfigApp app = catalog.Find(appKey)!;
        string email = SignUpService.Normalize(AddressOf(request.Email));
        DateTime now = time.GetUtcNow().UtcDateTime;

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);

        // Someone who has an account needs no code: they are let in at once.
        TableUser? user = await context.User.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (user is not null)
        {
            await Grant(context, appKey, user, caller, cancellationToken);
            AccessMail access = AccessMail.Compose(app.Name, app.Address);
            MailOutcomeEnum sent = await senderMail.Send(email, access.Subject, access.Body);

            return new() { ID = Guid.Empty, Code = string.Empty, TimeExpires = now, Email = email, Mail = sent, IsGranted = true };
        }

        string code = serviceInviteCode.NewCode();
        TableInvite invite = new()
        {
            AppKey = appKey,
            EmailBound = email,
            CodeHash = serviceInviteCode.Hash(code),
            CreatedByUserID = callerID,
            TimeExpires = now.AddMinutes(request.ExpiryMinutes)
        };
        context.Invite.Add(invite);
        await context.SaveChangesAsync(cancellationToken);

        // Only after the invite is saved: a mail with a code that does not work is worse than no mail.
        InviteMail mail = InviteMail.Compose(app.Name, code, request.ExpiryMinutes, app.Address);
        MailOutcomeEnum outcome = await senderMail.Send(email, mail.Subject, mail.Body);

        return new() { ID = invite.ID, Code = code, TimeExpires = invite.TimeExpires, Email = email, Mail = outcome };
    }

    /// <summary>The caller's own invites to the app.</summary>
    public async Task<List<ResponseInvite>> List(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await RequireInviter(appKey, callerID, cancellationToken);
        DateTime now = time.GetUtcNow().UtcDateTime;

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        List<TableInvite> invites = await context.Invite.AsNoTracking()
            .Where(x => x.AppKey == appKey && x.CreatedByUserID == callerID)
            .OrderBy(x => x.TimeCreated)
            .ToListAsync(cancellationToken);
        List<Guid> usedBy = [.. invites.Where(x => x.UsedByUserID is not null).Select(x => x.UsedByUserID!.Value)];
        Dictionary<Guid, string> emails = await context.User.Where(x => usedBy.Contains(x.ID)).ToDictionaryAsync(x => x.ID, x => x.Email, cancellationToken);

        return
        [
            .. invites.Select(x => new ResponseInvite
            {
                ID = x.ID,
                Email = x.EmailBound,
                TimeCreated = x.TimeCreated,
                TimeExpires = x.TimeExpires,
                Status = x.StatusAt(now),
                UsedByUserID = x.UsedByUserID,
                UsedByEmail = x.UsedByUserID is { } id ? emails.GetValueOrDefault(id) : null
            })
        ];
    }

    public async Task<ResponseInviteOptions> Options(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        await RequireInviter(appKey, callerID, cancellationToken);
        ConfigRegistration config = configRegistration.CurrentValue;

        return new() { ExpiryMinutesList = [.. config.InviteExpiryMinutesList], DefaultMinutes = config.InviteExpiryDefaultMinutes };
    }

    public async Task Revoke(string appKey, Guid callerID, Guid inviteID, CancellationToken cancellationToken)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;

        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        TableInvite invite = await context.Invite.FirstOrDefaultAsync(x => x.ID == inviteID && x.AppKey == appKey, cancellationToken) ?? throw new InviteNotFoundException();
        if (invite.CreatedByUserID != callerID) await serviceAccess.Require(callerID, appKey, AppRightEnum.ManageUsers, cancellationToken);

        // One that is used, expired or revoked is left as it is, so asking twice is not an error.
        if (invite.StatusAt(now) != InviteStatusEnum.Waiting) return;

        invite.TimeRevoked = now;
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A code typed by someone who already has an account: the app's default role, if the invite is for their address.</summary>
    public async Task Redeem(string appKey, Guid callerID, string code, CancellationToken cancellationToken)
    {
        await using AccountsContext context = await factory.CreateDbContextAsync(cancellationToken);
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        TableUser user = await context.User.SingleAsync(x => x.ID == callerID, cancellationToken);
        await serviceSignUp.UseInvite(context, appKey, user.Email, code, user.ID, cancellationToken);

        if (!await context.Membership.AnyAsync(x => x.UserID == callerID && x.AppKey == appKey && x.RoleID != null, cancellationToken))
        {
            TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);
            await serviceMembership.Give(context, callerID, appKey, app.DefaultRoleID, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task Grant(AccountsContext context, string appKey, TableUser user, ResponseAccess caller, CancellationToken cancellationToken)
    {
        TableMembership? membership = await context.Membership.FirstOrDefaultAsync(x => x.UserID == user.ID && x.AppKey == appKey, cancellationToken);
        // Someone who already has a role keeps it, and the owner needs none.
        if (serviceAccess.IsOwner(user) || membership?.RoleID is not null) return;

        // Letting someone back in undoes a manager's decision, so it takes a manager.
        if (membership is not null && (caller.Rights & (int)AppRightEnum.ManageUsers) == 0) throw RefusedException.Forbidden("Their access was taken away. Someone who may manage users has to give it back.");

        TableApp app = await context.App.SingleAsync(x => x.Key == appKey, cancellationToken);
        await serviceMembership.Give(context, user.ID, appKey, app.DefaultRoleID, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private Task<ResponseAccess> RequireInviter(string appKey, Guid callerID, CancellationToken cancellationToken)
    {
        // Nobody but the owner has anything to do on the login server, so there is nothing to invite to.
        if (appKey == ConfigApps.AccountsKey) throw RefusedException.Forbidden("Nobody can be invited to the login server.");

        return serviceAccess.Require(callerID, appKey, AppRightEnum.Invite, cancellationToken);
    }

    // "Jane <jane@example.com>" is what pasting from a mail client gives: only the address itself is kept.
    private static string AddressOf(string entered)
    {
        string trimmed = entered.Trim();

        return MailboxAddress.TryParse(trimmed, out MailboxAddress? mailbox) ? mailbox.Address : trimmed;
    }
}
