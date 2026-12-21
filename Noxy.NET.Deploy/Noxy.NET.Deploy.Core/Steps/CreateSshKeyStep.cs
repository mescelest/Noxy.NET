namespace Noxy.NET.Deploy.Steps;

// Makes the SSH key on this PC when there is none (ssh-keygen, no passphrase).
public class CreateSshKeyStep : DeployStep
{
    public override string Name => "Create an SSH key on this PC";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string keyFile = context.Settings.KeyFileFor(context.App);
        if (File.Exists(keyFile) && File.Exists(keyFile + ".pub"))
        {
            context.Say("There is an SSH key already.");
            return;
        }

        context.Say("Creating an SSH key on this PC...");
        Directory.CreateDirectory(Path.GetDirectoryName(keyFile)!);
        await context.RunLocal("ssh-keygen", "ssh-keygen", ["-q", "-t", "ed25519", "-f", keyFile, "-N", ""], null, token);
    }
}
