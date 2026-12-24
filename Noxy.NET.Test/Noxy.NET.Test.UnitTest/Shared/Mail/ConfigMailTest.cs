using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Test.Shared.Mail;

public class ConfigMailTest
{
    private static List<ValidationResult> Validate(ConfigMail config)
    {
        List<ValidationResult> resultList = [];
        Validator.TryValidateObject(config, new(config), resultList, true);

        return resultList;
    }

    private static ConfigMail Complete(string username = "", string password = "")
    {
        return new() { Host = "smtp.example.com", From = "noreply@example.com", Username = username, Password = password };
    }

    [Fact]
    public void Empty_IsValid_AndMailIsOff()
    {
        ConfigMail config = new();

        Assert.Empty(Validate(config));
        Assert.False(config.IsConfigured);
        Assert.Equal(587, config.Port);
    }

    [Fact]
    public void Complete_IsValid_WithAndWithoutSignIn()
    {
        Assert.Empty(Validate(Complete()));
        Assert.Empty(Validate(Complete("u", "p")));
        Assert.True(Complete().IsConfigured);
    }

    [Theory]
    [InlineData("", "noreply@example.com", "", "", "", "Host")]
    [InlineData("", "", "", "", "https://music.example.com", "Host,From")]
    [InlineData("smtp.example.com", "", "", "", "", "From")]
    [InlineData("smtp.example.com", "noreply@example.com", "u", "", "", "Password")]
    [InlineData("smtp.example.com", "noreply@example.com", "", "p", "", "Username")]
    public void Half_NamesWhatIsMissing(string host, string from, string username, string password, string serverAddress, string missing)
    {
        ConfigMail config = new() { Host = host, From = from, Username = username, Password = password, ServerAddress = serverAddress };

        string message = string.Join(' ', Validate(config).Select(x => x.ErrorMessage));

        foreach (string name in missing.Split(',')) Assert.Contains($"Mail:{name}", message);
    }

    [Fact]
    public void From_ThatIsNoAddress_IsRefused()
    {
        ConfigMail config = new() { Host = "smtp.example.com", From = "noreply" };

        Assert.Contains("Mail:From", Assert.Single(Validate(config)).ErrorMessage);
    }
}
