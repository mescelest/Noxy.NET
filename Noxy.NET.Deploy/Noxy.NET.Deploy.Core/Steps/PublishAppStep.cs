namespace Noxy.NET.Deploy.Steps;

// Builds the API for the server's runtime into the scratch folder (publish).
public class PublishAppStep : DeployStep
{
    public const string FolderName = "publish";

    public override string Name => "Publish the app";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string output = Path.Combine(context.Scratch, FolderName);
        Directory.CreateDirectory(context.Scratch);
        if (Directory.Exists(output)) Directory.Delete(output, true);

        context.Say($"Publishing ({context.Server.Runtime})...");
        await context.RunLocal("dotnet publish", "dotnet", ["publish", context.Paths.Api, "-c", "Release", "-r", context.Server.Runtime, "--self-contained", "-o", output], null, token);
    }
}
