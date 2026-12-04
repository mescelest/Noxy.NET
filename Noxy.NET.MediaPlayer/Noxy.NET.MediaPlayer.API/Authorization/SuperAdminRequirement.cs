using Microsoft.AspNetCore.Authorization;

namespace Noxy.NET.MediaPlayer.API.Authorization;

/// <summary>Met only by a super admin: derived from the config, not a right a role can hold.</summary>
public sealed class SuperAdminRequirement : IAuthorizationRequirement;
