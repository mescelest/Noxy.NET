using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FormModelInviteTest
{
    private static bool IsValid(string email)
    {
        FormModelInvite model = new() { Email = email, ExpiryMinutes = 60 };

        return Validator.TryValidateObject(model, new(model), [], true);
    }

    [Theory]
    [InlineData("a@example.com", true)]
    [InlineData("", false)]
    [InlineData("not-an-email", false)]
    [InlineData("a@", false)]
    public void FormModelInvite_RejectsABadEmail(string email, bool expected)
    {
        Assert.Equal(expected, IsValid(email));
    }
}
