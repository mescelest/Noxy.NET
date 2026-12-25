using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace Noxy.NET.Accounts.API;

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
        builder.Services.AddOptions<ConfigApps>()
            .Configure<IConfiguration>((apps, configuration) => configuration.GetSection(ConfigApps.SectionName).Bind(apps.List))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddOptions<ConfigJwt>().BindConfiguration(ConfigJwt.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigRegistration>().BindConfiguration(ConfigRegistration.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddOptions<ConfigGoogle>().BindConfiguration(ConfigGoogle.SectionName).ValidateOnStart();
        builder.Services.AddOptions<ConfigMail>().BindConfiguration(ConfigMail.SectionName).ValidateDataAnnotations().ValidateOnStart();

        // Not AddAccounts: the shared account handlers and tables are one server per app, this one is all apps at once.
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IMailSender, SmtpMailSender>();
        builder.Services.AddSingleton<IPasswordHashService, PasswordHashService>();
        builder.Services.AddSingleton<ITokenService, TokenService>();
        builder.Services.AddSingleton<IInviteCodeService, InviteCodeService>();
        builder.Services.AddSingleton<IGoogleTokenService, GoogleTokenService>();

        builder.Services.AddServerPersistence((services, options) => options.UseSqlite(services.GetRequiredService<IOptions<ConfigConnectionString>>().Value.Database));
        builder.Services.AddSingleton<AppCatalog>();
        builder.Services.AddHostedService<DatabaseInitializer>();
        builder.Services.AddSingleton<AccessService>();
        builder.Services.AddSingleton<MembershipService>();
        builder.Services.AddSingleton<SignUpService>();
        builder.Services.AddSingleton<SignInService>();
        builder.Services.AddSingleton<TokenIssuer>();
        builder.Services.AddSingleton<InviteService>();
        builder.Services.AddSingleton<RequestService>();
        builder.Services.AddSingleton<AccountService>();
        builder.Services.AddSingleton<RoleService>();
        builder.Services.AddSingleton<AppDataService>();
        // A redirect is not an answer: following one could reach a page that says 200 and deleted nothing.
        builder.Services.AddHttpClient(AppDataService.ClientName, client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddApiForwardedHeaders();

        builder.Services.AddOptions<ConfigRateLimitAuth>().BindConfiguration(ConfigRateLimitAuth.SectionName).ValidateDataAnnotations().ValidateOnStart();
        builder.Services.AddRateLimiter(options =>
        {
            options.AddSlidingWindowPolicy<ConfigRateLimitAuth>(AccountApiConstants.RateLimitPolicyAuth);
            options.RejectWithRetryAfter((services, _) => services.GetRequiredService<IOptions<ConfigRateLimitAuth>>().Value);
        });

        builder.Services.AddAppAuthentication();

        builder.Services.AddSingleton(new AccountServerIdentity("Noxy.NET.Accounts"));

        // The shared library is referenced for its helpers; its own AuthController must not come along.
        builder.Services.AddControllers().ConfigureApplicationPartManager(manager =>
        {
            foreach (ApplicationPart part in manager.ApplicationParts.Where(x => x.Name == typeof(AccountApiConstants).Assembly.GetName().Name).ToList())
            {
                manager.ApplicationParts.Remove(part);
            }
        });

        WebApplication app = builder.Build();

        if (app.Services.GetRequiredService<IOptions<ConfigForwardedHeaders>>().Value.KnownProxyList.Length > 0) app.UseForwardedHeaders();

        app.UseExceptionHandler();
        app.UseRateLimiter();
        if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();

        // A route that is not there, or of an app this server does not know, is 404 and not a demand to sign in.
        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint() is null || (context.Request.RouteValues.TryGetValue("app", out object? key) && context.RequestServices.GetRequiredService<AppCatalog>().Find((string)key!) is null))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(context);
        });

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        await app.RunAsync();
    }
}
