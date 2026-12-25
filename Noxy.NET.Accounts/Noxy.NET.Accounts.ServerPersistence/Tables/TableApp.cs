using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Accounts.ServerPersistence.Tables;

/// <summary>What an app's Administrators have chosen. The app itself (name, address, secret) comes from the settings.</summary>
[Table("App")]
[PrimaryKey(nameof(Key))]
public class TableApp
{
    [MaxLength(64)]
    public required string Key { get; set; }

    public RegistrationModeEnum RegistrationMode { get; set; }

    // No foreign key: the role points back at the app, and the service that sets this checks it.
    public Guid DefaultRoleID { get; set; }
}
