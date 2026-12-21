using System.Security.Cryptography;
using System.Text;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Builds the setup script from the ticked parts, uploads it, runs it with sudo and removes it from both sides.
public class RunSetupScriptStep(IReadOnlySet<string> partSet, string adminEmail) : DeployStep
{
    private const string RemoteFolder = "/tmp";

    public override string Name => "Run the setup on the server";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        ServerSettings server = context.Server;
        string remoteFile = $"{RemoteFolder}/{server.Service}-setup.sh";
        // A new secret and setup key each run: they are only used when the secrets file does not exist yet.
        string script = SetupScript.Build(server, partSet, adminEmail, RandomHex(32), RandomHex(8));

        Directory.CreateDirectory(context.Scratch);
        string localFile = Path.Combine(context.Scratch, "setup.sh");
        await File.WriteAllTextAsync(localFile, script, new UTF8Encoding(false), token);
        try
        {
            await context.Remote.UploadFile(localFile, remoteFile, token);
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

    private void SayNotes(DeployContext context, ServerSettings server)
    {
        if (partSet.Contains(SetupScript.PartHttps))
        {
            context.Say($"HTTPS: {server.Domain} must point to this server, and ports 80 and 443 must reach it, or the certificate cannot be fetched.", LogLevelEnum.Warning);
        }

        if (partSet.Contains(SetupScript.PartService) && !server.HasDomain)
        {
            context.Say("Plain HTTP: without a domain the API is reachable without encryption. Add a domain in Settings to get HTTPS.", LogLevelEnum.Warning);
        }
    }

    private static string RandomHex(int byteCount) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(byteCount));
}
