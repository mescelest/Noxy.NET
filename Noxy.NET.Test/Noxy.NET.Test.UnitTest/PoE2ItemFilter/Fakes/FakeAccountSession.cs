using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// The account, the sync and the flush in one, noting what was asked in order.
public class FakeAccountSession(FakeAccountStorage storage) : IAccountSession, ILibrarySync, ILibraryFlush
{
    public List<string> CallList { get; } = [];
    public LibraryCounts Counts { get; set; } = new(0, 0);
    public string? Failure { get; set; }
    public bool IsOwner { get; set; }
    public bool HasAccess { get; set; } = true;
    public bool IsRequested { get; set; }
    public bool IsGoogleClosed { get; set; }

    public bool IsUnsent { get; set; }
    public bool IsMoved { get; set; }

    public event Action<string?>? Reported;
    public event Action<IReadOnlyList<MergeConflict>>? ConflictsFound;

    public void Report(string? problem) => Reported?.Invoke(problem);

    public void Find(IReadOnlyList<MergeConflict> conflictList) => ConflictsFound?.Invoke(conflictList);

    public Task<bool> HasUnsent() => Task.FromResult(IsUnsent);

    public Task<bool> Retry()
    {
        CallList.Add("Retry");
        return Task.FromResult(IsMoved);
    }

    public void Answer(IReadOnlyDictionary<MergeStamp, MergeChoiceEnum> answers) => CallList.Add($"Answer {string.Join(", ", answers.Values)}");

    public Task SignUp(string address, string email, string password, string? inviteCode) => Enter("SignUp", address, email);

    public Task SignIn(string address, string email, string password) => Enter("SignIn", address, email);

    public async Task<bool> SignInWithGoogle(string address, string? inviteCode)
    {
        if (IsGoogleClosed) return false;

        await Enter("SignInWithGoogle", address, "google@example.com");
        return true;
    }

    public Task SignOut()
    {
        CallList.Add("SignOut");
        storage.Data = storage.Data! with { RefreshToken = null, IsLinked = false };
        return Task.CompletedTask;
    }

    public Task<LibraryCounts> Count() => Task.FromResult(Counts);

    public Task Link(bool isAddingMine)
    {
        CallList.Add($"Link {isAddingMine}");
        storage.Data = storage.Data! with { IsLinked = true };
        return Task.CompletedTask;
    }

    public Task Flush()
    {
        CallList.Add("Flush");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ResponseInvite>?> GetInviteList() => Task.FromResult<IReadOnlyList<ResponseInvite>?>(IsOwner ? [] : null);

    public Task<ResponseInviteOptions> GetInviteOptions() => Task.FromResult(new ResponseInviteOptions { ExpiryMinutesList = [60], DefaultMinutes = 60 });

    public Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes)
    {
        if (Failure is not null) throw new RemoteException(Failure);

        return Task.FromResult(new ResponseInviteCreated { ID = Guid.NewGuid(), Code = "CODE", TimeExpires = DateTime.UtcNow });
    }

    public Task RevokeInvite(Guid id) => Task.CompletedTask;

    public Task<ResponseAccess> GetAccess() => Task.FromResult(new ResponseAccess { Email = "me@example.com", HasAccess = HasAccess, IsRequested = IsRequested });

    public Task RequestAccess()
    {
        CallList.Add("RequestAccess");
        IsRequested = true;
        return Task.CompletedTask;
    }

    public Task RedeemCode(string code)
    {
        CallList.Add($"Redeem {code}");
        if (Failure is not null) throw new RemoteException(Failure);

        HasAccess = true;
        return Task.CompletedTask;
    }

    private Task Enter(string call, string address, string email)
    {
        CallList.Add(call);
        if (Failure is not null) throw new RemoteException(Failure);

        storage.Data = new(address, email, "token", false);
        return Task.CompletedTask;
    }
}
