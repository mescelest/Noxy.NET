using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Noxy.NET.Shared.Server.LoginServer;

// A service on the login server has none of the shared account endpoints.
public class WithoutAccountControllers : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (TypeInfo controller in feature.Controllers.Where(x => x.AsType() == typeof(AuthController)).ToList())
        {
            feature.Controllers.Remove(controller);
        }
    }
}
