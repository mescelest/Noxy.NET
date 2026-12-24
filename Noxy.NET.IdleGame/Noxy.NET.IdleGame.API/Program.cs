using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Noxy.NET.IdleGame.API.Configurations;
using Noxy.NET.IdleGame.API.Services;
using Noxy.NET.IdleGame.Domain;
using Noxy.NET.IdleGame.ServerPersistence;

namespace Noxy.NET.IdleGame.API;

// A named class, not top-level statements: a second top-level Program would clash with the other servers' in the tests.
public static class Program
{
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });

        builder.Services.AddOptions<ConfigConnectionString>().BindConfiguration(ConfigConnectionString.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigCleanup>().BindConfiguration(ConfigCleanup.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigGame>().BindConfiguration(ConfigGame.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigGameRegistration>().BindConfiguration(ConfigGameRegistration.SectionName).ValidateOnStart();

        builder.Services.AddAccounts("Noxy Idle");
        builder.Services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Singleton);
        builder.Services.AddServerPersistence((services, options) => options.UseSqlite(services.GetRequiredService<IOptions<ConfigConnectionString>>().Value.Database));
        builder.Services.AddSingleton<IRegistrationPolicy, ServerRegistrationPolicy>();
        builder.Services.AddHostedService<TokenCleanupService>();

        builder.Services.AddSingleton(services =>
        {
            ConfigGame config = services.GetRequiredService<IOptions<ConfigGame>>().Value;

            return new GameContent(config.BuildingCycleSeconds, config.BuildingCycleGold, config.WorkerCycleSeconds, config.WorkerCycleGold);
        });
        builder.Services.AddSingleton<GameRules>();
        builder.Services.AddSingleton<GameViewBuilder>();
        builder.Services.AddSingleton<GameService>();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddApiForwardedHeaders();

        builder.Services.AddOptions<ConfigRateLimitAuth>().BindConfiguration(ConfigRateLimitAuth.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddRateLimiter(options =>
        {
            options.AddSlidingWindowPolicy<ConfigRateLimitAuth>(AccountApiConstants.RateLimitPolicyAuth);
            options.RejectWithRetryAfter((services, _) => services.GetRequiredService<IOptions<ConfigRateLimitAuth>>().Value);
        });

        builder.Services.AddAccountAuthentication();

        builder.Services.AddSingleton(new AccountServerIdentity("Noxy.NET.IdleGame"));
        builder.Services.AddControllers();

        WebApplication app = builder.Build();

        if (app.Services.GetRequiredService<IOptions<ConfigForwardedHeaders>>().Value.KnownProxyList.Length > 0) app.UseForwardedHeaders();

        app.UseExceptionHandler();
        app.UseRateLimiter();
        if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        await app.RunAsync();
    }
}
