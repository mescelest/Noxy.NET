using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RequestSignInToCommandTest
{
    [Fact]
    public void ToCommand_CarriesTheEmailAndThePassword()
    {
        CommandAuthenticationSignIn command = new RequestSignIn { Email = "user@example.com", Password = "a-long-enough-password" }.ToCommand();

        Assert.Equal("user@example.com", command.Email);
        Assert.Equal("a-long-enough-password", command.Password);
    }
}
