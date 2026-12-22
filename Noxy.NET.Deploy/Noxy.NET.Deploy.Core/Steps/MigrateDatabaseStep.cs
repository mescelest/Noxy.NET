namespace Noxy.NET.Deploy.Steps;

// Migrates the downloaded copy, on this PC.
public class MigrateDatabaseStep : DeployStep
{
    public override string Name => "Migrate the database";
    public override bool CanCancel => false;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        context.Say("Migrating...");
        await context.RunLocal("dotnet ef", "dotnet", ["ef", "database", "update", "--project", context.Paths.Persistence, "--startup-project", context.Paths.Api, "--connection", $"Data Source={DownloadDatabaseStep.LocalFile(context)}"], null, token);
    }
}
