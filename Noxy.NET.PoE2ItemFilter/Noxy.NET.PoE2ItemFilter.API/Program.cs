using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Noxy.NET.PoE2ItemFilter.API.Authorization;
using Noxy.NET.PoE2ItemFilter.API.Configurations;
using Noxy.NET.PoE2ItemFilter.API.Services;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;
using Noxy.NET.PoE2ItemFilter.Storage;

namespace Noxy.NET.PoE2ItemFilter.API;

// A named class, not top-level statements: a second top-level Program would clash with the media player's in the tests.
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
        builder.Services.AddOptions<ConfigLibrary>().BindConfiguration(ConfigLibrary.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigCleanup>().BindConfiguration(ConfigCleanup.SectionName).ValidateDataAnnotations().ValidateOnStart();

        builder.Services.AddAccounts("Magpie");
        builder.Services.AddMediator(options => options.ServiceLifetime = ServiceLifetime.Singleton);
        builder.Services.AddServerPersistence((services, options) => options.UseSqlite(services.GetRequiredService<IOptions<ConfigConnectionString>>().Value.Database));

        // The server has no game data: it checks that an item is one, not which base types it names.
        builder.Services.AddSingleton<IBaseTypeCatalog, EmptyBaseTypeCatalog>();
        builder.Services.AddSingleton<LibraryItemCodec>();
        builder.Services.AddSingleton<IPackageCodec, PackageCodec>();
        builder.Services.AddHostedService<TokenCleanupService>();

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
        builder.Services.AddSingleton<IAuthorizationHandler, AdministratorAuthorizationHandler>();
        builder.Services.AddAuthorizationBuilder().AddPolicy(PolicyNames.Administrator, policy => policy.AddRequirements(new AdministratorRequirement()));

        builder.Services.AddSingleton(new AccountServerIdentity("Noxy.NET.PoE2ItemFilter"));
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
