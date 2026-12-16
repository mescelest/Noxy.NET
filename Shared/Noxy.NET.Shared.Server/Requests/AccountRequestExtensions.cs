namespace Noxy.NET.Shared.Server.Requests;

public static class AccountRequestExtensions
{
    public static CommandAuthenticationSignUp ToCommand(this RequestSignUp request)
    {
        return new(request.Email, request.Password, request.InviteCode, request.SetupKey);
    }

    public static CommandAuthenticationSignIn ToCommand(this RequestSignIn request)
    {
        return new(request.Email, request.Password);
    }

    public static CommandAuthenticationSignInGoogle ToCommand(this RequestSignInGoogle request)
    {
        return new(request.IdToken, request.InviteCode);
    }

    public static CommandAuthenticationRefresh ToCommand(this RequestRefresh request)
    {
        return new(request.RefreshToken);
    }

    public static CommandInviteCreate ToCommand(this RequestInviteCreate request, Guid userID)
    {
        return new(userID, request.Email, request.ExpiryMinutes);
    }
}
