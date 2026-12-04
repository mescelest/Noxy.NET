using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FormModelInviteCodeTest
{
    private static bool IsValid(string code)
    {
        FormModelInviteCode model = new() { Code = code };

        return Validator.TryValidateObject(model, new(model), [], true);
    }

    [Fact]
    public void ACode_IsRequired()
    {
        Assert.False(IsValid(""));
        Assert.False(IsValid("   "));
        Assert.True(IsValid("abc"));
    }
}
