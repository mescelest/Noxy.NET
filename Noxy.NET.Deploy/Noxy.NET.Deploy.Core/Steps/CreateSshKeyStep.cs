using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Makes the SSH key on this PC when there is none (ssh-keygen, no passphrase).
public class CreateSshKeyStep : DeployStep
{
    public override string Name => "Create an SSH key on this PC";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string keyFile = context.Server.KeyFile;
        if (keyFile.Length == 0) throw new DeployStepException("No key file is chosen. Choose one, or type where to put a new one.");

        context.Say($"The key file for {context.Server.User} is {keyFile}.");
        if (File.Exists(keyFile) && File.Exists(keyFile + ".pub"))
        {
            context.Say("There is an SSH key there already.");
            return;
        }

        // A private key with no public one (ssh-keygen would ask before it overwrote it): the public one is made from it.
        if (File.Exists(keyFile))
        {
            context.Say("The public key is missing: making it from the private key...");
            string publicKey = await context.ReadLocal("ssh-keygen", "ssh-keygen", ["-y", "-f", keyFile], token);
            await File.WriteAllTextAsync(keyFile + ".pub", publicKey + "\n", token);
            return;
        }

        context.Say("Creating an SSH key on this PC...");
        Directory.CreateDirectory(Path.GetDirectoryName(keyFile)!);
        await context.RunLocal("ssh-keygen", "ssh-keygen", ["-q", "-t", "ed25519", "-f", keyFile, "-N", ""], null, token);
    }
}
