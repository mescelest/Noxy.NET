namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeMailSender : IMailSender
{
    public MailOutcomeEnum Outcome { get; set; } = MailOutcomeEnum.NotConfigured;
    public List<(string To, string Subject, string Body)> SentList { get; } = [];

    // Runs as the mail is sent, to look at what is already saved by then.
    public Action? OnSend { get; set; }

    public Task<MailOutcomeEnum> Send(string to, string subject, string body)
    {
        OnSend?.Invoke();
        SentList.Add((to, subject, body));

        return Task.FromResult(Outcome);
    }
}
