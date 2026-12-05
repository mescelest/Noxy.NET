using System.Net;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class SessionService(IAuthApiClient clientAuthApi, IGoogleSignInService serviceGoogleSignIn, ISessionStorage storageSession, IServerAddressStorage storageServerAddress, TimeProvider time) : ISessionService
{
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    // The access token only ever lives here, never on disk. Null expiry means the token carried none: it is used until the server says otherwise.
    private string? _accessToken;
    private DateTime? _accessTokenExpires;

    // A refresh token is stored and the last restore could not reach the server.
    private bool _hasOfflineSession;

    // The Google ID token of an attempt that the server answered with "invite needed", so a retry with a code does not open the Google account picker again. Memory only.
    private string? _pendingGoogleToken;

    public bool IsSignedIn => _accessToken is not null;

    public bool HasSession => IsSignedIn || _hasOfflineSession;

    public event Action? Changed;

    public async Task SignUp(string email, string password, string? inviteCode = null, string? setupKey = null)
    {
        await Apply(await clientAuthApi.SignUp(email, password, inviteCode, setupKey), true, SignInMethodEnum.Password);
    }

    public async Task SignIn(string email, string password)
    {
        await Apply(await clientAuthApi.SignIn(email, password), true, SignInMethodEnum.Password);
    }

    public async Task<bool> SignInWithGoogle(string? inviteCode = null, CancellationToken cancellationToken = default)
    {
        // Only a try with a code reuses the token: a new sign-in always lets the user pick the account.
        string? idToken = inviteCode is not null ? _pendingGoogleToken : null;
        _pendingGoogleToken = null;
        idToken ??= await serviceGoogleSignIn.GetIdToken(cancellationToken);
        if (idToken is null) return false;

        try
        {
            await Apply(await clientAuthApi.SignInGoogle(idToken, inviteCode), true, SignInMethodEnum.Google);
            return true;
        }
        catch (ApiException exception) when (exception.IsInviteRequired || exception.IsInviteInvalid)
        {
            // The server wants a code (or another one) for the same account: the next try uses this token again.
            _pendingGoogleToken = idToken;
            throw;
        }
    }

    public void DiscardGoogleSignIn()
    {
        _pendingGoogleToken = null;
    }

    public async Task<RestoreResultEnum> TryRestore()
    {
        if (await storageSession.GetRefreshToken() is null) return RestoreResultEnum.NoSession;

        try
        {
            if (await Refresh())
            {
                SetOfflineSession(false);
                return RestoreResultEnum.SignedIn;
            }

            return RestoreResultEnum.Rejected;
        }
        catch (Exception exception) when (exception is HttpRequestException or ServerAddressMissingException or TaskCanceledException || IsServerTrouble(exception))
        {
            // The server could not be reached: the stored token is still good, so it stays. The user is not signed in yet, but has a session: the app shows what is on the device and tries again.
            SetOfflineSession(true);
            return RestoreResultEnum.Offline;
        }
    }

    // A server that answers with an error of its own (5xx, too many requests, a timeout) has not rejected the token: the session is kept and the app tries again.
    private static bool IsServerTrouble(Exception exception)
    {
        return exception is ApiException { Status: >= HttpStatusCode.InternalServerError or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests };
    }

    private void SetOfflineSession(bool value)
    {
        if (_hasOfflineSession == value) return;

        _hasOfflineSession = value;
        Changed?.Invoke();
    }

    public async Task SignOut()
    {
        bool wasSignedIn = IsSignedIn;
        _accessToken = null;
        _accessTokenExpires = null;
        bool hadOfflineSession = _hasOfflineSession;
        _hasOfflineSession = false;
        await storageSession.ClearRefreshToken();
        await storageSession.ClearSignInMethod();

        if (wasSignedIn || hadOfflineSession) Changed?.Invoke();
    }

    public async Task<SignInMethodEnum?> GetSignInMethod()
    {
        return await storageSession.GetSignInMethod();
    }

    public async Task<string?> GetAccessToken()
    {
        if (_accessToken is null) return null;

        if (_accessTokenExpires is { } expires && expires - time.GetUtcNow().UtcDateTime <= TimeSpan.FromSeconds(PresentationConstants.RefreshMarginSeconds))
        {
            await Refresh();
        }

        return _accessToken;
    }

    public async Task<bool> Refresh()
    {
        // Refresh tokens are single use, so callers that arrive together share one refresh: whoever gets the lock after another refresh succeeded just takes its result.
        string? before = _accessToken;

        await _refreshLock.WaitAsync();
        try
        {
            if (_accessToken != before) return IsSignedIn;

            string? refreshToken = await storageSession.GetRefreshToken();
            if (refreshToken is null)
            {
                await SignOut();
                return false;
            }

            try
            {
                await Apply(await clientAuthApi.Refresh(refreshToken), before is null);
                return true;
            }
            catch (ApiException exception) when (exception.Status is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                await SignOut();
                return false;
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // The method is given by a sign in or a sign up, and not by a refresh: a refresh keeps the one that is saved.
    private async Task Apply(ResponseAuthentication tokens, bool raiseChanged, SignInMethodEnum? method = null)
    {
        _accessToken = tokens.AccessToken;
        _accessTokenExpires = tokens.AccessToken.GetAccessTokenExpires();
        _hasOfflineSession = false;
        await storageSession.SetRefreshToken(tokens.RefreshToken);
        if (method is not null)
        {
            await storageSession.SetSignInMethod(method.Value);

            // A sign in or a sign up has worked on the address, so a server that was only being tried is now saved.
            await storageServerAddress.ConfirmAddress();
        }

        if (raiseChanged) Changed?.Invoke();
    }
}
