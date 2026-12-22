using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// SQLite has no idempotent migration script, so the database is pulled down, migrated here and sent back, with the service stopped by the plan.
// The order of the three database steps is the safety: backup before download, no upload unless the migration succeeded.
public class DownloadDatabaseStep : DeployStep
{
    public override string Name => "Back up and download the database";
    public override bool CanCancel => false;

    public static string LocalFolder(DeployContext context) => Path.Combine(context.Scratch, "db");
    public static string LocalFile(DeployContext context) => Path.Combine(LocalFolder(context), context.App.DatabaseFile);

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string db = context.Server.RemoteDb;
        string folder = LocalFolder(context);
        Directory.CreateDirectory(context.Scratch);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        if (!await context.TestRemote($"test -f {ShellQuote.Of(db)}", token))
        {
            context.Say("No database on the server yet, creating one.", LogLevelEnum.Warning);
            return;
        }

        string backup = $"{db}.bak-{DateTime.Now:yyyyMMdd-HHmmss}";
        context.Say("Backing up and downloading the database...");
        await context.RunRemote($"cp {ShellQuote.Of(db)} {ShellQuote.Of(backup)}", token);
        context.Say($"Backup on the server: {backup}", LogLevelEnum.Warning);
        await context.Remote.DownloadMatching(context.Server.DataDir, context.App.DatabaseFile, folder, token);
    }
}
