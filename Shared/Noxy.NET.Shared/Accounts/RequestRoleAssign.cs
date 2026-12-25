namespace Noxy.NET.Shared.Accounts;

public class RequestRoleAssign
{
    /// <summary>Null takes the role away.</summary>
    public Guid? RoleID { get; set; }
}
