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
        HashSet<string> scriptPartSet = partSet.Where(part => part is SetupScript.PartPackages or SetupScript.PartSwap or SetupScript.PartService or SetupScript.PartHttps).ToHashSet();

        List<DeployStep> stepList = [];
        if (deploy) stepList.Add(new StopServiceStep());
        if (scriptPartSet.Count > 0) stepList.Add(new RunSetupScriptStep(scriptPartSet, adminEmail));
        if (deploy) stepList.AddRange([new PublishAppStep(), new UploadAppStep(), new MakeExecutableStep(), new DatabaseUpdateStep()]);

        return new("Set up the server", stepList, deploy ? [new StartServiceStep()] : []);
    }
}
