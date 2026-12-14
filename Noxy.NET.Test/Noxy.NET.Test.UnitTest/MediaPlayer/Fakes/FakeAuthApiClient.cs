using System.Net;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAuthApiClient(TimeProvider time) : IAuthApiClient
{
    private int _serial;

    // What was called, in order, for example "SignIn:a@example.com" or "Refresh:refresh-1".
    public List<string> CallList { get; } = [];

    // The invite code and setup key of each sign-up, in order.
    public List<(string? InviteCode, string? SetupKey)> SignUpExtraList { get; } = [];

    // The invite code of each Google sign-in, in order.
    public List<string?> GoogleInviteCodeList { get; } = [];

    // What GetRegistrationMode answers.
    public RegistrationModeEnum Mode { get; set; } = RegistrationModeEnum.Open;

    // Failures for the next calls, one each, before Failure applies.
    public Queue<Exception> FailureQueue { get; } = [];

    // What Probe answers, the addresses it was asked about, and, when set, a task it waits for before answering so a test can hold a check open.
    public bool ProbeResult { get; set; } = true;
    public List<string> ProbeAddressList { get; } = [];
    public Task? ProbeGate { get; set; }
    // When set, only these addresses answer.
    public HashSet<string>? ProbeReachableSet { get; set; }

    public int RefreshCount { get; private set; }

    // The access token of the most recent answer, or null before any.
    public string? LastAccessToken { get; private set; }

    // Fails the next calls with this, for as long as it is set.
    public Exception? Failure { get; set; }

    // When set, a refresh waits for it before answering, so tests can hold several callers at once.
    public Task? RefreshGate { get; set; }

    // How long the tokens this fake hands out last.
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(15);

    public static ApiException Rejected(HttpStatusCode status = HttpStatusCode.Unauthorized)
    {
        return new(status, "Invalid credentials.");
    }

    public Task<ResponseAuthentication> SignUp(string email, string password, string? inviteCode = null, string? setupKey = null)
    {
        SignUpExtraList.Add((inviteCode, setupKey));
        return Respond($"SignUp:{email}");
    }

    public Task<ResponseAuthentication> SignIn(string email, string password)
    {
        return Respond($"SignIn:{email}");
    }

    public Task<ResponseAuthentication> SignInGoogle(string idToken, string? inviteCode = null)
    {
        GoogleInviteCodeList.Add(inviteCode);
        return Respond($"SignInGoogle:{idToken}");
    }

    public Task<RegistrationModeEnum> GetRegistrationMode()
    {
        CallList.Add("GetRegistrationMode");
        return Failure is not null ? Task.FromException<RegistrationModeEnum>(Failure) : Task.FromResult(Mode);
    }

    public async Task<bool> Probe(string address, CancellationToken cancellationToken = default)
    {
        ProbeAddressList.Add(address);
        if (ProbeGate is not null) await ProbeGate;

        return ProbeReachableSet?.Contains(address) ?? ProbeResult;
    }

    public async Task<ResponseAuthentication> Refresh(string refreshToken)
    {
        RefreshCount++;
        if (RefreshGate is not null) await RefreshGate;

        return await Respond($"Refresh:{refreshToken}");
    }

    private Task<ResponseAuthentication> Respond(string call)
    {
        CallList.Add(call);
        if (FailureQueue.TryDequeue(out Exception? queued)) return Task.FromException<ResponseAuthentication>(queued);
        if (Failure is not null) return Task.FromException<ResponseAuthentication>(Failure);

        _serial++;
        LastAccessToken = AccessTokenFactory.Create(time.GetUtcNow().UtcDateTime.Add(Lifetime), $"access-{_serial}");
        return Task.FromResult(new ResponseAuthentication
        {
            AccessToken = LastAccessToken,
            RefreshToken = $"refresh-{_serial}"
        });
    }
}
