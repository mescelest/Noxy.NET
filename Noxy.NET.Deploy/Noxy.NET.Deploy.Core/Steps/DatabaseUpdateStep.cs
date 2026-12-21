using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// SQLite has no idempotent migration script, so the database is pulled down, migrated here and sent back, with the service stopped by the plan.
// The order is the safety: backup before download, no upload unless the migration succeeded. It cannot be cancelled once begun, so a database is never left half-written.
public class DatabaseUpdateStep : DeployStep
{
    public override string Name => "Migrate the database";
    public override bool CanCancel => false;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string db = context.Server.RemoteDb;
        string folder = Path.Combine(context.Scratch, "db");
        Directory.CreateDirectory(context.Scratch);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        string localDb = Path.Combine(folder, context.App.DatabaseFile);

        if (await context.TestRemote($"test -f {ShellQuote.Of(db)}", token))
        {
            string backup = $"{db}.bak-{DateTime.Now:yyyyMMdd-HHmmss}";
            context.Say("Backing up and downloading the database...");
            await context.RunRemote($"cp {ShellQuote.Of(db)} {ShellQuote.Of(backup)}", token);
            context.Say($"Backup on the server: {backup}", LogLevelEnum.Warning);
            await context.Remote.DownloadMatching(context.Server.DataDir, context.App.DatabaseFile, folder, token);
        }
        else
        {
            context.Say("No database on the server yet, creating one.", LogLevelEnum.Warning);
        }

        context.Say("Migrating...");
        await context.RunLocal("dotnet ef", "dotnet", ["ef", "database", "update", "--project", context.Paths.Persistence, "--startup-project", context.Paths.Api, "--connection", $"Data Source={localDb}"], null, token);

        context.Say("Uploading the database...");
        await context.Remote.UploadFile(localDb, db, token);
        // The old write-ahead files belong to the replaced database.
        await context.RunRemote($"rm -f {ShellQuote.Of(db + "-wal")} {ShellQuote.Of(db + "-shm")}", token);
    }
}
