using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class PcInstallerPlan
{
    // Installing runs the installer in the background into the folder; building only puts the installer in the folder.
    // findIscc is for tests: they must not depend on what is installed on the PC they run on.
    public static DeployPlan Build(bool install, string folder, Func<DeploySettings, string?>? findIscc = null)
    {
        PcBuild build = new();
        List<DeployStep> stepList = [new FindInstallerToolStep(build, findIscc ?? IsccFinder.Locate), new PublishPcAppStep(build), new MakeInstallerStep(build)];
        stepList.Add(install ? new InstallPcAppStep(folder) : new CopyResultStep(folder, PcBuild.SetupFile));

        return new(install ? "Build and install the PC app" : "Build the PC installer", stepList, []);
    }
}
