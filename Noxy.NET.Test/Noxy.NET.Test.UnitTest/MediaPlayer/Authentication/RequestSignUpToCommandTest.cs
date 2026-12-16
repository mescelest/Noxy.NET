using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RequestSignUpToCommandTest
{
    [Fact]
    public void ToCommand_CarriesTheEmailAndThePassword()
    {
        CommandAuthenticationSignUp command = new RequestSignUp { Email = "user@example.com", Password = "a-long-enough-password" }.ToCommand();

        Assert.Equal("user@example.com", command.Email);
        Assert.Equal("a-long-enough-password", command.Password);
    }
}
