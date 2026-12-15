using Microsoft.AspNetCore.Authorization;

namespace Noxy.NET.PoE2ItemFilter.API.Authorization;

/// <summary>Met only by an owner of the server: derived from the config.</summary>
public sealed class AdministratorRequirement : IAuthorizationRequirement;
