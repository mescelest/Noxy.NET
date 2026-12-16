using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RequestSignInGoogleToCommandTest
{
    [Fact]
    public void ToCommand_CarriesTheIdToken()
    {
        CommandAuthenticationSignInGoogle command = new RequestSignInGoogle { IdToken = "id-token" }.ToCommand();

        Assert.Equal("id-token", command.IdToken);
    }
}
