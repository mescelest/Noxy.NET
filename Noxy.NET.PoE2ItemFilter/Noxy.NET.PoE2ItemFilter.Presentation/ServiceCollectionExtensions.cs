using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPoE2ItemFilterPresentation(this IServiceCollection services)
    {
        services.AddSingleton<FilterCompilerService>();
        // Scoped, not singleton: it takes the Fluxor state, which is scoped to the web view.
        services.AddScoped<LibraryWatcher>();
        services.AddScoped<ILibraryFlush>(provider => provider.GetRequiredService<LibraryWatcher>());
        services.AddScoped<SyncReportWatcher>();
        services.AddScoped<SyncRetryWatcher>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
