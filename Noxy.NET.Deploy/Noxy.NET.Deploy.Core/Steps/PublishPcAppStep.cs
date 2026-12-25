using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Steps;

// Builds the Windows app self-contained into the scratch folder. Files an earlier run left are removed first, so they are never taken for this run's.
public class PublishPcAppStep(PcBuild build) : DeployStep
{
    public override string Name => "Build the PC app";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string project = context.Paths.WindowsAppProject;
        build.Framework = await context.ReadLocal("Reading the target framework", "dotnet", ["msbuild", project, "-getProperty:NoxyWindowsTfm"], token);
        build.Version = await context.ReadLocal("Reading the version", "dotnet", ["msbuild", project, "-getProperty:ApplicationDisplayVersion"], token);

        string publish = PcBuild.PublishFolder(context);
        foreach (string folder in new[] { publish, PcBuild.OutputFolder(context) })
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        Directory.CreateDirectory(context.Scratch);
        context.Say($"Building version {build.Version} ({build.Framework})...");
        await context.RunLocal("dotnet publish", "dotnet", ["publish", project, "-c", "Release", "-f", build.Framework, "--self-contained", "true", "-o", publish], null, token);

        if (!File.Exists(Path.Combine(publish, context.App.ExeName!))) throw new DeployStepException($"The build gave no {context.App.ExeName!} in {publish}.");
    }
}
