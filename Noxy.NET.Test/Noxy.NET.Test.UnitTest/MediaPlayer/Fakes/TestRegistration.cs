using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

/// <summary>The real gate and invite code service over the fake store, with a server that has an owner and is open, so tests of other things can sign up. A test of the gate changes the mode or the config.</summary>
public sealed class TestRegistration
{
    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";

    public TestRegistration(FakeStore store, TimeProvider time)
    {
        Config = new(new() { AdministratorEmailList = [OwnerEmail], SetupKey = SetupKey });
        Codes = new();
        Gate = new(Config, Codes, time);
        store.ServerSetting.RegistrationMode = RegistrationModeEnum.Open;
    }

    public FakeOptionsMonitor<ConfigRegistration> Config { get; }
    public InviteCodeService Codes { get; }
    public RegistrationGateService Gate { get; }
}
