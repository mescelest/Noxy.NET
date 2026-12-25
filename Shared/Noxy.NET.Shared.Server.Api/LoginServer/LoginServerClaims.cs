namespace Noxy.NET.Shared.Server.LoginServer;

public static class LoginServerClaims
{
    /// <summary>Present when the person has a role in this service.</summary>
    public const string Access = "access";

    public const string Administrator = "administrator";

    /// <summary>The <see cref="AppRightEnum" /> flags.</summary>
    public const string Rights = "rights";
}
