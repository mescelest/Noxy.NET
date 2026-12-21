using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class HostKeyPolicyTest
{
    [Fact]
    public void NothingSaved_AsksTheUser() => Assert.Equal(HostKeyDecisionEnum.AskUser, HostKeyPolicy.Check(null, "SHA256:a"));

    [Fact]
    public void Same_Trusts() => Assert.Equal(HostKeyDecisionEnum.Trust, HostKeyPolicy.Check("SHA256:a", "SHA256:a"));

    [Fact]
    public void Different_Rejects() => Assert.Equal(HostKeyDecisionEnum.Reject, HostKeyPolicy.Check("SHA256:a", "SHA256:b"));
}
