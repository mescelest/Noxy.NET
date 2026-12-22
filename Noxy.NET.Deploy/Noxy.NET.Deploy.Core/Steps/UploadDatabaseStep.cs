using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Deploy.Steps;

// Sends the migrated database back over the old one. It cannot be cancelled once begun, so a database is never left half-written.
public class UploadDatabaseStep : DeployStep
{
    public override string Name => "Upload the database";
    public override bool CanCancel => false;

    public override async Task Run(DeployContext context, CancellationToken token)
    {
        string db = context.Server.RemoteDb;
        context.Say("Uploading the database...");
        await context.Remote.UploadFile(DownloadDatabaseStep.LocalFile(context), db, text => context.Say(text, LogLevelEnum.Info), token);
        // The old write-ahead files belong to the replaced database.
        await context.RunRemote($"rm -f {ShellQuote.Of(db + "-wal")} {ShellQuote.Of(db + "-shm")}", token);
    }
}
