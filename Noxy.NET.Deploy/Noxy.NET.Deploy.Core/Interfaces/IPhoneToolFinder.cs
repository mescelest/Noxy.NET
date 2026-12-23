namespace Noxy.NET.Deploy.Interfaces;

// Where the tools that sign the phone app are. Both throw a DeployStepException when the tool is not found.
public interface IPhoneToolFinder
{
    // keytool, of a JDK.
    string FindKeytool();

    // apksigner, of the Android SDK.
    string FindApksigner(string sdkFolder);
}
