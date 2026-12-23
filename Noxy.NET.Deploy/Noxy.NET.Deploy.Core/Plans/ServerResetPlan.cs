using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

// Gives the server an empty database in place of the one it has, which is kept as a backup. For when the old one is not worth migrating.
public static class ServerResetPlan
{
    public static DeployPlan Build(bool publish)
    {
        List<DeployStep> stepList = [new StopServiceStep()];
        if (publish) stepList.AddRange([new PublishAppStep(), new UploadAppStep(), new MakeExecutableStep()]);
        stepList.AddRange([new BackupDatabaseStep(), new CreateDatabaseStep(), new UploadDatabaseStep()]);
        return new("Start the database over", stepList, [new StartServiceStep()]);
    }
}
