using Noxy.NET.Deploy.Interfaces;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

public class FakePhoneToolFinder : IPhoneToolFinder
{
    public string FindKeytool() => "keytool";
    public string FindApksigner(string sdkFolder) => "apksigner.bat";
}
