using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Adds the public key to the server's authorized keys, once: the server asks for the password this time, never again.
public class InstallSshKeyStep : DeployStep
{
    public override string Name => "Add the key to the server";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string publicKeyFile = context.Server.KeyFile + ".pub";
        if (!File.Exists(publicKeyFile)) throw new DeployStepException($"The public key {publicKeyFile} does not exist.");

        string key = ShellQuote.Of(File.ReadAllText(publicKeyFile).Trim());
        context.Say($"Adding the key to the server {context.Settings.ServerFor(context.App).Target}. If the key is not accepted yet, the server's password is asked once.");
        await context.RunRemote($"mkdir -p ~/.ssh && chmod 700 ~/.ssh && {{ grep -qxF {key} ~/.ssh/authorized_keys 2>/dev/null || echo {key} >> ~/.ssh/authorized_keys; }}; chmod 600 ~/.ssh/authorized_keys", token);
    }
}
