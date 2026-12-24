namespace Noxy.NET.Shared.Server.Interfaces;

public interface IMailSender
{
    /// <summary>
    ///     Sends a plain text mail. Never throws: the outcome says what happened. No cancellation token, so that a caller who goes away does not stop a mail about something already saved; a send has its own timeout.
    /// </summary>
    Task<MailOutcomeEnum> Send(string to, string subject, string body);
}
