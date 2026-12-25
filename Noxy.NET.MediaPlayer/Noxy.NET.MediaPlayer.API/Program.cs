using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.API;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.API.Hubs;
using Noxy.NET.MediaPlayer.Application;
using Noxy.NET.MediaPlayer.Domain.Declarations;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Development validates the container when the host is built; production must too, so a handler that cannot be constructed stops the start-up instead of failing the first request that publishes after its commit.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Services.AddOpenApi();

// Each appsettings section the API reads is bound to a config class and validated at startup.
builder.Services.AddOptions<ConfigConnectionString>().BindConfiguration(ConfigConnectionString.SectionName).ValidateDataAnnotations().ValidateOnStart();

builder.Services.AddApplication();
// Only the media player's own handlers: the shared account library is referenced for what the services share, and its handlers belong to the login server.
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Singleton;
    options.Assemblies = [typeof(Noxy.NET.MediaPlayer.Application.BackgroundServices.UploadWorker), typeof(ApiConstants)];
});
builder.Services.AddPersistence((services, options) => options.UseSqlite(services.GetRequiredService<IOptions<ConfigConnectionString>>().Value.Database));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddApiForwardedHeaders();
builder.Services.AddApiRateLimiting();
builder.Services.AddApiAuthentication();
builder.Services.AddApiSignalR();
builder.Services.AddApiResponseCompression();
builder.Services.AddControllers();

WebApplication app = builder.Build();

// First, so that everything after it (the https redirect, the rate limits) sees the client and not the proxy. Off while no proxy is named: any client could send these headers.
if (app.Services.GetRequiredService<IOptions<ConfigForwardedHeaders>>().Value.KnownProxyList.Length > 0) app.UseForwardedHeaders();

app.UseExceptionHandler();
app.UseResponseCompression();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapLoginServerEndpoints(ServerIdentity.Name);
app.MapHub<MediaHub>(ApplicationConstants.MediaHubPath);

await app.RunAsync();
