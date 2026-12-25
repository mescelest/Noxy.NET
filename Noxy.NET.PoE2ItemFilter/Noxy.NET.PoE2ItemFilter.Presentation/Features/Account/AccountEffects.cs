using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

public class AccountEffects(IAccountSession session, ILibrarySync sync, IAccountStorage storage, ILibraryFlush library)
{
    [EffectMethod]
    public Task HandleLoad(AccountLoadAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            AccountData? data = await storage.Read();
            dispatcher.Dispatch(new AccountLoadedAction(data));
            if (data is { IsSignedIn: true }) await Resume(dispatcher, data);
        });
    }

    [EffectMethod]
    public Task HandleSignIn(SignInAction action, IDispatcher dispatcher)
    {
        return Enter(dispatcher, () => session.SignIn(action.Address, action.Email, action.Password));
    }

    [EffectMethod]
    public Task HandleSignUp(SignUpAction action, IDispatcher dispatcher)
    {
        return Enter(dispatcher, () => session.SignUp(action.Address, action.Email, action.Password, action.InviteCode));
    }

    // A closed browser is not a failure. A missing client secret is, and says which file.
    [EffectMethod]
    public Task HandleSignInGoogle(SignInGoogleAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            try
            {
                if (await session.SignInWithGoogle(action.Address, action.InviteCode)) await Entered(dispatcher);
                else dispatcher.Dispatch(new AccountLoadedAction(await storage.Read()));
            }
            catch (InvalidOperationException exception)
            {
                dispatcher.Dispatch(new AccountFailedAction(exception.Message));
            }
        });
    }

    [EffectMethod]
    public Task HandleSignOut(SignOutAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            // What is still waiting goes to the server while there is still a session to send it with.
            await library.Flush();
            await session.SignOut();
            dispatcher.Dispatch(new AccountLoadedAction(await storage.Read()));
        });
    }

    [EffectMethod]
    public Task HandleLink(LinkAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, () => Link(dispatcher, action.IsAddingMine));
    }

    [EffectMethod]
    public Task HandleSyncNow(SyncNowAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            if (await storage.Read() is { IsSignedIn: true } data)
            {
                // Asked again each time: access can be given or taken away while the app is open.
                if (!await LoadAccess(dispatcher)) return;
                if (!data.IsLinked)
                {
                    await Offer(dispatcher);
                    return;
                }
            }

            await library.Flush();
            dispatcher.Dispatch(new LibraryLoadAction());
        });
    }

    // A refused refresh signs the user out on the way, which only the saved account tells.
    [EffectMethod]
    public async Task HandleSyncReported(SyncReportedAction action, IDispatcher dispatcher)
    {
        if (action.Problem is null) return;

        AccountData? data = await storage.Read();
        dispatcher.Dispatch(new AccountLoadedAction(data));
        if (data is not { IsSignedIn: true }) return;

        try
        {
            await LoadAccess(dispatcher);
        }
        catch (Exception exception) when (exception is RemoteException or IOException or UnauthorizedAccessException)
        {
            // The problem of the sync is already shown.
        }
    }

    [EffectMethod]
    public Task HandleInviteCreate(InviteCreateAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            try
            {
                await LoadOwner(dispatcher, await session.CreateInvite(action.Email, action.ExpiryMinutes));
            }
            finally
            {
                dispatcher.Dispatch(new InviteFinishedAction());
            }
        });
    }

    [EffectMethod]
    public Task HandleInviteRevoke(InviteRevokeAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            await session.RevokeInvite(action.ID);
            await LoadOwner(dispatcher, null);
        });
    }

    [EffectMethod]
    public Task HandleAccessRequest(AccessRequestAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            await session.RequestAccess();
            await LoadAccess(dispatcher);
        });
    }

    [EffectMethod]
    public Task HandleCodeRedeem(CodeRedeemAction action, IDispatcher dispatcher)
    {
        return RunSafe(dispatcher, async () =>
        {
            await session.RedeemCode(action.Code);
            if (await storage.Read() is { IsSignedIn: true } data) await Resume(dispatcher, data);
        });
    }

    private Task Enter(IDispatcher dispatcher, Func<Task> enter)
    {
        return RunSafe(dispatcher, async () =>
        {
            await enter();
            await Entered(dispatcher);
        });
    }

    private async Task Entered(IDispatcher dispatcher)
    {
        AccountData? data = await storage.Read();
        dispatcher.Dispatch(new AccountLoadedAction(data));
        if (data is not null) await Resume(dispatcher, data);
    }

    // With access: the choice about the libraries if it is still to be made, and the invites.
    private async Task Resume(IDispatcher dispatcher, AccountData data)
    {
        if (!await LoadAccess(dispatcher)) return;

        if (!data.IsLinked) await Offer(dispatcher);
        await LoadOwner(dispatcher, null);
    }

    private async Task<bool> LoadAccess(IDispatcher dispatcher)
    {
        ResponseAccess access = await session.GetAccess();
        dispatcher.Dispatch(new AccessLoadedAction(access));

        return access.HasAccess;
    }

    // With nothing on the device there is nothing to choose: the server's library is taken.
    private async Task Offer(IDispatcher dispatcher)
    {
        LibraryCounts counts = await sync.Count();

        if (counts.Local == 0) await Link(dispatcher, false);
        else dispatcher.Dispatch(new AccountLinkChoiceAction(counts));
    }

    private async Task Link(IDispatcher dispatcher, bool isAddingMine)
    {
        await library.Flush();
        await sync.Link(isAddingMine);
        dispatcher.Dispatch(new AccountLoadedAction(await storage.Read()));
        dispatcher.Dispatch(new LibraryLoadAction());
    }

    private async Task LoadOwner(IDispatcher dispatcher, ResponseInviteCreated? created)
    {
        if (await session.GetInviteList() is not { } inviteList) return;

        dispatcher.Dispatch(new AccountOwnerLoadedAction(new(inviteList, await session.GetInviteOptions(), created)));
    }

    private static async Task RunSafe(IDispatcher dispatcher, Func<Task> process)
    {
        try
        {
            await process();
        }
        catch (Exception exception) when (exception is RemoteException or IOException or UnauthorizedAccessException)
        {
            dispatcher.Dispatch(new AccountFailedAction(exception.Message));
        }
    }
}
