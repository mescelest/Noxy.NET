using System.Security.Cryptography;
using System.Text;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Builds the setup script of one ticked part, uploads it, runs it with sudo and removes it from both sides.
public class RunSetupScriptStep(string part, IReadOnlySet<string> allPartSet, string adminEmail) : DeployStep
{
    private const string RemoteFolder = "/tmp";

    public override string Name => part switch
    {
        SetupScript.PartPackages => "Install packages",
        SetupScript.PartSwap => "Make the swap file",
        SetupScript.PartService => "Create the secrets file and the service",
        SetupScript.PartHttps => "Set up HTTPS",
        _ => throw new InvalidOperationException($"Unknown setup part '{part}'.")
    };

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        ServerSettings server = context.Server;
        string remoteFile = $"{RemoteFolder}/{server.Service}-setup.sh";
        // A new secret and setup key each run: they are only used when the secrets file does not exist yet.
        // Every ticked part is checked before the first one runs.
        SetupScript.Build(server, allPartSet, adminEmail, string.Empty, string.Empty);
        string script = SetupScript.Build(server, new HashSet<string> { part }, adminEmail, RandomHex(32), RandomHex(8), LoginServerOf(context.Settings.ServerFor(DeployApp.Accounts)));

        Directory.CreateDirectory(context.Scratch);
        string localFile = Path.Combine(context.Scratch, "setup.sh");
        await File.WriteAllTextAsync(localFile, script, new UTF8Encoding(false), token);
        try
        {
            await context.Remote.UploadFile(localFile, remoteFile, text => context.Say(text, LogLevelEnum.Info), token);
        }
        finally
        {
            File.Delete(localFile);
        }

        await context.RunRemote($"chmod 600 {remoteFile}", token);
        SayNotes(context, server);
        // The status is kept and the file removed whatever happened; "(exit n)" instead of "exit n" keeps the shell alive for the next command.
        await context.RunRemote($"bash {remoteFile}; status=$?; rm -f {remoteFile}; (exit $status)", token);
    }

    // Where the login server is reached, as far as the settings tell; empty while it has no machine.
    private static string LoginServerOf(ServerSettings login)
    {
        if (login.HasDomain) return $"https://{login.Domain}";

        return login.Address.Length > 0 ? $"http://{login.Address}:{login.Port}" : string.Empty;
    }

    private void SayNotes(DeployContext context, ServerSettings server)
    {
        if (part == SetupScript.PartHttps)
        {
            context.Say($"HTTPS: {server.Domain} must point to this server, and ports 80 and 443 must reach it, or the certificate cannot be fetched.", LogLevelEnum.Warning);
        }

        if (part == SetupScript.PartService && !server.HasDomain)
        {
            context.Say("Plain HTTP: without a domain the API is reachable without encryption. Add a domain in Settings to get HTTPS.", LogLevelEnum.Warning);
        }
    }

    private static string RandomHex(int byteCount) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(byteCount));
}
