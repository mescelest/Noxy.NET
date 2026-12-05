using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Session;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

public class FeatureRightsEffects(IAdminService serviceAdmin, IState<FeatureRightsState> stateRights, ILogger<FeatureRightsEffects> logger)
{
    // Bumped when the user signs out: a read that started before it belongs to the previous account and is dropped.
    private int _generation;

    // Offline or failing keeps the previous state, so the buttons stay as they were; the failure is kept for a page that has nothing else to show.
    [EffectMethod]
    public async Task Load(ActionRightsLoad action, IDispatcher dispatcher)
    {
        int generation = Volatile.Read(ref _generation);
        try
        {
            ResponseMyRights rights = await serviceAdmin.GetMyRights();
            RegistrationModeEnum mode = await serviceAdmin.GetRegistrationMode();
            if (generation != Volatile.Read(ref _generation)) return;

            dispatcher.Dispatch(new ActionRightsLoaded(RightSet.FromMask(rights.Rights, rights.IsAdministrator), rights.Email, rights.RoleName, mode));
        }
        catch (Exception exception)
        {
            // The type only is logged: the message of a failed call is not needed to know that the rights could not be read.
            logger.LogWarning("The rights could not be read ({ExceptionType}).", exception.GetType().Name);
            if (generation == Volatile.Read(ref _generation)) dispatcher.Dispatch(new ActionRightsFailed(exception.ToActionMessage()));
        }
    }

    // After signing in, and after a stored session was restored. A user who is already loaded is not read again by every session change.
    [EffectMethod]
    public Task LoadOnSignIn(ActionSessionChanged action, IDispatcher dispatcher)
    {
        if (!action.HasSession) Interlocked.Increment(ref _generation);
        if (action.IsSignedIn && !stateRights.Value.IsLoaded) dispatcher.Dispatch(new ActionRightsLoad());

        return Task.CompletedTask;
    }
}
