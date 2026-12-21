using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Plans;

public static class PhoneInstallPlan
{
    // The phone is checked before the long build, and the APK says who signed it before it is installed.
    // Building only puts the signed APK in apkFolder; installing sends it to the phone.
    public static DeployPlan Build(bool install, string apkFolder = "", string? keyFolder = null, PhoneToolFinders? finders = null)
    {
        PhoneBuild build = new(keyFolder ?? PhoneBuild.DefaultKeyFolder, finders ?? PhoneToolFinders.Default);
        List<DeployStep> stepList = [new PrepareSigningKeyStep(build)];
        if (install) stepList.Add(new CheckPhoneStep());
        stepList.AddRange([new PublishPhoneAppStep(build), new VerifyApkStep(build)]);
        stepList.Add(install ? new AdbInstallStep() : new CopyResultStep(apkFolder, PhoneBuild.Apk));

        return new(install ? "Build and install the phone app" : "Build the phone APK", stepList, []);
    }
}
