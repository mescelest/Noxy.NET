using Mediator;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerInviteCreate(
    IAccountUnitOfWorkFactory factoryUnitOfWork,
    IInviteCodeService serviceInviteCode,
    IOptionsMonitor<ConfigRegistration> configRegistration,
    IOptionsMonitor<ConfigMail> configMail,
    IMailSender senderMail,
    AccountProduct product,
    TimeProvider time) : ICommandHandler<CommandInviteCreate, ResponseInviteCreated>
{
    public async ValueTask<ResponseInviteCreated> Handle(CommandInviteCreate command, CancellationToken cancellationToken)
    {
        // Only the choices the server allows: the app asks the server for them.
        if (!configRegistration.CurrentValue.IsInviteExpiryAllowed(command.ExpiryMinutes)) throw new InvalidInviteExpiryException();

        string code = serviceInviteCode.NewCode();
        EntityInvite invite = new()
        {
            EmailBound = AddressOf(command.Email).ToLowerInvariant(),
            CodeHash = serviceInviteCode.Hash(code),
            CreatedByUserID = command.UserID,
            TimeExpires = time.GetUtcNow().UtcDateTime.AddMinutes(command.ExpiryMinutes)
        };

        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();
        uow.Invites.AddInvite(invite);
        await uow.Commit(cancellationToken);

        // Only after the invite is saved: a mail with a code that does not work is worse than no mail.
        InviteMail mail = InviteMail.Compose(product.Name, code, command.ExpiryMinutes, configMail.CurrentValue.ServerAddress);
        MailOutcomeEnum outcome = await senderMail.Send(invite.EmailBound, mail.Subject, mail.Body);

        return new() { ID = invite.ID, Code = code, TimeExpires = invite.TimeExpires, Email = invite.EmailBound, Mail = outcome };
    }

    // "Jane <jane@example.com>" is what pasting from a mail client gives: sign-up compares the whole address, so only the address itself is kept. What cannot be read as one stays as it was typed.
    private static string AddressOf(string entered)
    {
        string trimmed = entered.Trim();

        return MailboxAddress.TryParse(trimmed, out MailboxAddress? mailbox) ? mailbox.Address : trimmed;
    }
}
