using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.MediaPlayer.Persistence.Mappers;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Handlers;
using Noxy.NET.Shared.Server.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Fixtures;

public sealed class DatabaseFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly DbContextOptions<DataContext> _options;

    public DatabaseFixture()
    {
        _connection.Open();

        _options = new DbContextOptionsBuilder<DataContext>().UseSqlite(_connection).Options;
        using (DataContext context = new(_options))
        {
            context.Database.EnsureCreated();
        }

        ConfigJwt config = new()
        {
            Secret = new('x', 64),
            Issuer = "test",
            Audience = "test",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 30
        };

        Time = new();
        GoogleTokenService = new();
        UoWFactory = new UnitOfWorkFactory(new ContextFactory(_options), new EntityToTableMapper(), new TableToEntityMapper());
        TokenService = new(Options.Create(config), Time);
        PasswordHashService servicePasswordHash = new();
        RegistrationConfig = new(new() { AdministratorEmailList = [OwnerEmail], SetupKey = SetupKey });
        InviteCodes = new();
        Registration = new(RegistrationConfig, InviteCodes, new RegistrationPolicy(), Time);
        SignUp = new(UoWFactory, servicePasswordHash, TokenService, Registration, Time);
        SignIn = new(UoWFactory, servicePasswordHash, TokenService);
        SignInGoogle = new(UoWFactory, GoogleTokenService, TokenService, Registration, Time);

        // Most tests are about something other than the gate, so the server starts open.
        SetRegistrationMode(RegistrationModeEnum.Open);
        Refresh = new(UoWFactory, TokenService, Time);
    }

    public const string OwnerEmail = "server-owner@example.com";
    public const string SetupKey = "the-setup-key";

    public FakeOptionsMonitor<ConfigRegistration> RegistrationConfig { get; }
    public InviteCodeService InviteCodes { get; }
    public RegistrationGateService Registration { get; }
    public FakeTimeProvider Time { get; }
    public FakeGoogleTokenService GoogleTokenService { get; }
    public IUnitOfWorkFactory UoWFactory { get; }
    public TokenService TokenService { get; }
    public HandlerAuthenticationSignUp SignUp { get; }
    public HandlerAuthenticationSignIn SignIn { get; }
    public HandlerAuthenticationSignInGoogle SignInGoogle { get; }
    public HandlerAuthenticationRefresh Refresh { get; }

    public void SetRegistrationMode(RegistrationModeEnum mode)
    {
        IUnitOfWork uow = UoWFactory.Create();
        try
        {
            uow.Admin.SetRegistrationMode(mode).GetAwaiter().GetResult();
        }
        finally
        {
            uow.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    // A separate context, for looking at the tables directly.
    public DataContext CreateContext()
    {
        return new(_options);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private sealed class ContextFactory(DbContextOptions<DataContext> options) : IDbContextFactory<DataContext>
    {
        public DataContext CreateDbContext()
        {
            return new(options);
        }
    }
}
