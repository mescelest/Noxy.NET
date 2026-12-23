namespace Noxy.NET.Deploy.Steps;

// Makes an empty database on this PC from the migrations, to be uploaded.
public class CreateDatabaseStep : DeployStep
{
    public override string Name => "Make an empty database";
    public override bool CanCancel => false;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        // A database left in the scratch folder would be migrated instead of a new one being made.
        string folder = DownloadDatabaseStep.LocalFolder(context);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        await new MigrateDatabaseStep().Run(context, token);
    }
}
