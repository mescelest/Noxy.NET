using System.Text;

namespace Noxy.NET.Accounts.API.Services;

/// <summary>The mail that says someone has been let into an app.</summary>
public sealed record AccessMail(string Subject, string Body)
{
    public static AccessMail Compose(string appName, string serverAddress)
    {
        StringBuilder body = new();
        body.AppendLine($"You now have access to {appName}.");
        body.AppendLine();
        body.AppendLine("Sign in with this email address.");
        if (!string.IsNullOrWhiteSpace(serverAddress)) body.AppendLine($"Server address: {serverAddress.Trim()}");

        return new($"You now have access to {appName}", body.ToString());
    }
}
