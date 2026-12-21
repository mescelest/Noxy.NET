using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Builds the signed APK into the scratch folder.
public class PublishPhoneAppStep(PhoneBuild build) : DeployStep
{
    public override string Name => "Build the phone app";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string project = context.Paths.AndroidAppProject;
        string framework = await context.ReadLocal("Reading the target framework", "dotnet", ["msbuild", project, "-getProperty:NoxyAndroidTfm"], token);

        // An APK left by an earlier run must never be taken for this one.
        string apk = PhoneBuild.Apk(context);
        if (File.Exists(apk)) File.Delete(apk);

        Directory.CreateDirectory(PhoneBuild.PublishFolder(context));
        context.Say($"Building ({framework})...");
        await context.RunLocal("dotnet publish", "dotnet", ["publish", project, "-c", "Release", "-f", framework, $"-p:NoxyKeyFolder={build.KeyFolder}", "-o", PhoneBuild.PublishFolder(context)], null, token);

        if (!File.Exists(apk)) throw new DeployStepException($"The build gave no APK at {apk} ({PhoneBuild.ApkName}).");
    }
}
