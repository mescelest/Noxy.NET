using System.ComponentModel.DataAnnotations;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Models;
using Noxy.NET.Deploy.Services;

namespace Noxy.NET.Test.Shared.Deploy;

public class FormModelLoginTest
{
    private static List<ValidationResult> Validate(object model)
    {
        List<ValidationResult> resultList = [];
        Validator.TryValidateObject(model, new(model), resultList, true);
        return resultList;
    }

    [Fact]
    public void Login_NeedsAUserAndAKeyFile_AndTrimsThem()
    {
        Assert.Equal(2, Validate(new FormModelLogin()).Count);
        Assert.Equal(new Login("work", @"C:\keys\id"), new FormModelLogin { User = " work ", KeyFile = @" C:\keys\id " }.ToLogin());
    }

    [Theory]
    [InlineData("mediaplayer", true)]
    [InlineData("magpie-2", true)]
    [InlineData("a.b_c@d", true)]
    [InlineData("my service", false)]
    [InlineData("a;b", false)]
    [InlineData("A", false)]
    [InlineData("", false)]
    [InlineData("-x", false)]
    public void ServiceName_IsValid_MatchesWhatASystemdUnitMayHold(string name, bool expected) => Assert.Equal(expected, ServiceName.IsValid(name));
}
