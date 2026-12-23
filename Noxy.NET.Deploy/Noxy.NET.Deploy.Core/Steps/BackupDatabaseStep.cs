using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Copies the database aside on the server, with what is only in its write-ahead file so far.
public class BackupDatabaseStep : DeployStep
{
    public override string Name => "Back up the database";
    public override bool CanCancel => false;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string db = context.Server.RemoteDb;
        if (!await context.TestRemote($"test -f {ShellQuote.Of(db)}", token))
        {
            context.Say("No database on the server yet, nothing to back up.", LogLevelEnum.Warning);
            return;
        }

        string backup = $"{db}.bak-{DateTime.Now:yyyyMMdd-HHmmss}";
        context.Say("Backing up the database...");
        await context.RunRemote($"cp {ShellQuote.Of(db)} {ShellQuote.Of(backup)}", token);
        // SQLite looks for the write-ahead file of a database under the database's own name.
        if (await context.TestRemote($"test -f {ShellQuote.Of(db + "-wal")}", token)) await context.RunRemote($"cp {ShellQuote.Of(db + "-wal")} {ShellQuote.Of(backup + "-wal")}", token);
        context.Say($"Backup on the server: {backup}", LogLevelEnum.Warning);
    }
}
