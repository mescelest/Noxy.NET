using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class ServerSetupPlan
{
    // Not a part of the script: publish the app and start the service as well.
    public const string PartDeploy = "deploy";

    // With the deploy part the service is stopped first (when it exists) and started in the finally step; without it nothing is stopped or started.
    public static DeployPlan Build(ServerSettings server, IReadOnlySet<string> partSet, string adminEmail)
    {
        bool deploy = partSet.Contains(PartDeploy);
        // In the order the script runs them.
        string[] scriptParts = [SetupScript.PartPackages, SetupScript.PartSwap, SetupScript.PartService, SetupScript.PartHttps];
        HashSet<string> scriptPartSet = scriptParts.Where(partSet.Contains).ToHashSet();

        List<DeployStep> stepList = [];
        if (deploy) stepList.Add(new StopServiceStep());
        stepList.AddRange(scriptParts.Where(scriptPartSet.Contains).Select(part => new RunSetupScriptStep(part, scriptPartSet, adminEmail)));
        if (deploy) stepList.AddRange([new PublishAppStep(), new UploadAppStep(), new MakeExecutableStep(), new DownloadDatabaseStep(), new MigrateDatabaseStep(), new UploadDatabaseStep()]);

        return new("Install the server", stepList, deploy ? [new StartServiceStep()] : []);
    }
}
