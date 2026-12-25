namespace Noxy.NET.Accounts.Presentation.Models;

/// <summary>Why a role cannot be edited or deleted.</summary>
public enum RoleBlockEnum
{
    BuiltIn,
    Own,
    Stronger,
    NoRight,
    IsDefault,
    InUse
}
