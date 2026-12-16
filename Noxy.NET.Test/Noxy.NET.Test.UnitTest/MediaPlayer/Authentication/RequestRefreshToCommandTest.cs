using Noxy.NET.Shared.Accounts;
using Noxy.NET.Shared.Server.Commands;
using Noxy.NET.Shared.Server.Requests;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RequestRefreshToCommandTest
{
    [Fact]
    public void ToCommand_CarriesTheRefreshToken()
    {
        CommandAuthenticationRefresh command = new RequestRefresh { RefreshToken = "refresh-token" }.ToCommand();

        Assert.Equal("refresh-token", command.RefreshToken);
    }
}
