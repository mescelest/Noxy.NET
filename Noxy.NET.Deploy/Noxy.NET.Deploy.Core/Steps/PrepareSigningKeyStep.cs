using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Steps;

// Finds keytool and apksigner, makes the signing key on the first run, and reads its SHA-1. A phone only takes an update signed with the same key, so half a key is never made good by making a new one.
public partial class PrepareSigningKeyStep(PhoneBuild build) : DeployStep
{
    public override string Name => "Check the signing key";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        if (build.KeyFolder.Length == 0) throw new DeployStepException("No signing key folder is chosen. Choose one on the Phone app page.");

        build.Keytool = build.Finders.FindKeytool();
        build.Apksigner = build.Finders.FindApksigner(context.Settings.SdkPath);

        bool hasKeystore = File.Exists(build.Keystore);
        bool hasPassword = File.Exists(build.PasswordFile);
        if (hasKeystore != hasPassword)
        {
            string missing = hasKeystore ? build.PasswordFile : build.Keystore;
            throw new DeployStepException($"Half of the signing key is missing: {missing}. Restore it from your backup.");
        }

        if (!hasKeystore) await CreateKey(context, token);

        string listing = await context.ReadLocal("Reading the key", build.Keytool,
            ["-list", "-v", "-keystore", build.Keystore, "-alias", PhoneBuild.KeyAlias, "-storepass:file", build.PasswordFile], token);
        Match match = Sha1Pattern().Match(listing);
        if (!match.Success) throw new DeployStepException("The SHA-1 of the signing key was not in keytool's output.");

        build.Fingerprint = match.Groups[1].Value;
        context.Say($"SHA-1 of your signing key: {build.Fingerprint}");
    }

    private async Task CreateKey(DeployContext context, CancellationToken token)
    {
        Directory.CreateDirectory(build.KeyFolder);

        // Twice: the Android signer reads one line for the store and the next for the key.
        string password = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        await File.WriteAllTextAsync(build.PasswordFile, $"{password}\n{password}\n", Encoding.ASCII, token);
        try
        {
            await context.RunLocal("Creating the key", build.Keytool,
                ["-genkeypair", "-keystore", build.Keystore, "-alias", PhoneBuild.KeyAlias, "-keyalg", "RSA", "-keysize", "4096", "-validity", "10000", "-dname", "CN=NoxyPlayer", "-storepass:file", build.PasswordFile, "-keypass:file", build.PasswordFile],
                null, token);
        }
        catch
        {
            // Half a key would stop every later run.
            if (!File.Exists(build.Keystore)) File.Delete(build.PasswordFile);
            throw;
        }

        context.Say($"Created your signing key in {build.KeyFolder}. Back that folder up.", LogLevelEnum.Warning);
        context.Say("Until the app on the phone is signed with it, do not run the app from the IDE: that removes the app and its data.", LogLevelEnum.Warning);
    }

    [GeneratedRegex(@"SHA1:\s*([0-9A-Fa-f:]+)")]
    private static partial Regex Sha1Pattern();
}
