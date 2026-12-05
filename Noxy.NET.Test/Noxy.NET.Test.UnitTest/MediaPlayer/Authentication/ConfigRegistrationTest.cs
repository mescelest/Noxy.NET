using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Configurations;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class ConfigRegistrationTest
{
    private static List<ValidationResult> Validate(ConfigRegistration config)
    {
        List<ValidationResult> resultList = [];
        Validator.TryValidateObject(config, new(config), resultList, true);
        return resultList;
    }

    [Fact]
    public void Default_IsValid_WithTheDocumentedChoices()
    {
        ConfigRegistration config = new();

        Assert.Empty(Validate(config));
        Assert.Equal([10, 60, 1440, 10080], config.InviteExpiryMinutesList);
        Assert.Equal(1440, config.InviteExpiryDefaultMinutes);
        Assert.Equal(30, config.SoftRemoveGraceDays);
        Assert.Empty(config.SuperAdminEmailList);
    }

    [Fact]
    public void IsSuperAdminEmail_IgnoresCaseAndSpaces()
    {
        ConfigRegistration config = new() { SuperAdminEmailList = ["  Owner@Example.COM "] };

        Assert.True(config.IsSuperAdminEmail("owner@example.com"));
        Assert.True(config.IsSuperAdminEmail(" OWNER@example.com"));
        Assert.False(config.IsSuperAdminEmail("other@example.com"));
    }

    [Fact]
    public void IsSuperAdminEmail_IgnoresBlankEntries()
    {
        ConfigRegistration config = new() { SuperAdminEmailList = ["", "  "] };

        Assert.False(config.IsSuperAdminEmail(string.Empty));
        Assert.False(config.HasSuperAdmin);
    }

    [Fact]
    public void IsInviteExpiryAllowed_IsTrueOnlyForTheChoicesInTheList()
    {
        ConfigRegistration config = new() { InviteExpiryMinutesList = [10, 60], InviteExpiryDefaultMinutes = 10 };

        Assert.True(config.IsInviteExpiryAllowed(60));
        Assert.False(config.IsInviteExpiryAllowed(61));
    }

    [Fact]
    public void Validation_Fails_WhenDefaultExpiryNotInList()
    {
        ConfigRegistration config = new() { InviteExpiryMinutesList = [10, 60], InviteExpiryDefaultMinutes = 1440 };

        Assert.NotEmpty(Validate(config));
    }

    [Fact]
    public void Validation_Fails_ForAnEmptyExpiryList()
    {
        ConfigRegistration config = new() { InviteExpiryMinutesList = [] };

        Assert.NotEmpty(Validate(config));
    }

    [Fact]
    public void Validation_Fails_ForAnExpiryOutsideTheRange()
    {
        ConfigRegistration config = new() { InviteExpiryMinutesList = [0, 1440] };

        Assert.NotEmpty(Validate(config));
    }
}
