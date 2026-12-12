using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

/// <summary>The settings of the server as a whole. There is one of these.</summary>
public class EntityServerSetting
{
    public RegistrationModeEnum RegistrationMode { get; set; } = RegistrationModeEnum.Closed;

    /// <summary>The role new accounts get; null for none.</summary>
    public Guid? DefaultRoleID { get; set; }

    /// <summary>Whether users are offered genre suggestions from an online source.</summary>
    public bool GenreSuggestionsEnabled { get; set; }
}
