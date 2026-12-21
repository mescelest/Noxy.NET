namespace Noxy.NET.Deploy.Steps;

public class UploadAppStep : DeployStep
{
    public override string Name => "Upload the app";

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        context.Say("Uploading...");
        await context.Remote.UploadFolder(Path.Combine(context.Scratch, PublishAppStep.FolderName), context.Server.AppDir, token);
    }
}
