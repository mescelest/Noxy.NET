using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class ServerUpdatePlan
{
    // The service is stopped first and started again in the finally step, also when something fails.
    public static DeployPlan Build(bool publish, bool migrate)
    {
        List<DeployStep> stepList = [new StopServiceStep()];
        if (publish) stepList.AddRange([new PublishAppStep(), new UploadAppStep(), new MakeExecutableStep()]);
        if (migrate) stepList.AddRange([new DownloadDatabaseStep(), new MigrateDatabaseStep(), new UploadDatabaseStep()]);
        return new("Upgrade the server", stepList, [new StartServiceStep()]);
    }
}
