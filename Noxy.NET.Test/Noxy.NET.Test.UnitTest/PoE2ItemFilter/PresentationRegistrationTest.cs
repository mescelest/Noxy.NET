using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.PoE2ItemFilter.Presentation;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PresentationRegistrationTest
{
    // Fluxor registers the store and every IState as scoped, and the web view gives the components a scope of their own. A singleton that takes a state would get the state of the root scope, which nothing dispatches to: the recovery copy would never be written.
    [Fact]
    public void FilterRecoveryWatcher_IsScoped_BecauseItTakesScopedFluxorState()
    {
        ServiceCollection services = new();

        services.AddPoE2ItemFilterPresentation();

        ServiceDescriptor descriptor = Assert.Single(services, x => x.ServiceType == typeof(FilterRecoveryWatcher));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }
}
