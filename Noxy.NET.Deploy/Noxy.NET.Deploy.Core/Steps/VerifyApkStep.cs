using System.Text.RegularExpressions;
using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// The wrong key on the phone costs an uninstall, so the APK itself says who signed it before it goes anywhere.
public partial class VerifyApkStep(PhoneBuild build) : DeployStep
{
    public override string Name => "Check who signed the APK";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string apk = PhoneBuild.Apk(context);
        string certificates = await context.ReadLocal("Reading the APK signature", build.Apksigner, ["verify", "--print-certs", apk], token);
        string signer = DigestPattern().Match(certificates).Groups[1].Value;
        if (!string.Equals(signer, build.Fingerprint.Replace(":", ""), StringComparison.OrdinalIgnoreCase))
        {
            throw new DeployStepException($"The APK is not signed with your key (its SHA-1 is {signer}). Nothing was installed.");
        }

        context.Say($"Built {apk}");
    }

    [GeneratedRegex(@"SHA-1 digest: ([0-9a-fA-F]+)")]
    private static partial Regex DigestPattern();
}
