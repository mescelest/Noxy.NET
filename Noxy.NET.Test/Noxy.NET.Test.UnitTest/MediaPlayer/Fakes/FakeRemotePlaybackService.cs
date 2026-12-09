using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeRemotePlaybackService : IRemotePlaybackService
{
    public event Action? Changed;

    public event Action? Registered;

    public event Action? TransferFailed;

    public event Action<List<ResponseSession>>? JoinPromptRequested;

    public PlaybackRoleEnum Role { get; set; } = PlaybackRoleEnum.Local;

    public List<ResponseDevice> DeviceList { get; set; } = [];

    public List<ResponseSession> SessionList { get; set; } = [];

    public Guid? OwnSessionID { get; set; }

    public RemoteState? Remote { get; set; }

    public Guid? ActiveDeviceID { get; set; }

    public TimeSpan LeftPosition { get; set; }

    public bool IsOnline { get; set; } = true;

    public bool HasSession { get; set; }

    public TimeSpan Position { get; set; }

    public int RegisterCount { get; private set; }

    public int MarkActiveCount { get; private set; }

    public List<Guid> JoinedList { get; } = [];

    public int LeaveCount { get; private set; }

    public TimeSpan GetPosition()
    {
        return Position;
    }

    public Task Rename() => Task.CompletedTask;

    public Task Register()
    {
        RegisterCount++;
        return Task.CompletedTask;
    }

    public void MarkActive()
    {
        MarkActiveCount++;
        Role = PlaybackRoleEnum.Active;
        HasSession = true;
        Changed?.Invoke();
    }

    public Task<bool> Join(Guid sessionID)
    {
        JoinedList.Add(sessionID);
        return Task.FromResult(true);
    }

    public Task Leave()
    {
        LeaveCount++;
        return Task.CompletedTask;
    }

    public void RaiseChanged()
    {
        Changed?.Invoke();
    }

    public void RaiseRegistered()
    {
        Registered?.Invoke();
    }

    public void RaiseTransferFailed()
    {
        TransferFailed?.Invoke();
    }
}
