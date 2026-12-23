using System.Net;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SignUpFailureTest
{
    [Theory]
    [InlineData(ApiErrorCodes.InviteRequired, SignUpFailureEnum.NeedsInvite)]
    [InlineData(ApiErrorCodes.InviteInvalid, SignUpFailureEnum.InviteInvalid)]
    [InlineData(ApiErrorCodes.SetupKeyInvalid, SignUpFailureEnum.NeedsSetupKey)]
    [InlineData(ApiErrorCodes.RegistrationClosed, SignUpFailureEnum.Closed)]
    [InlineData(ApiErrorCodes.AccountBanned, SignUpFailureEnum.Banned)]
    [InlineData(null, SignUpFailureEnum.Other)]
    [InlineData("something-else", SignUpFailureEnum.Other)]
    public void From_MapsTheCode(string? code, SignUpFailureEnum expected)
    {
        Assert.Equal(expected, SignUpFailure.From(new ApiException(HttpStatusCode.Forbidden, "Title", null, code)));
    }

    [Fact]
    public void From_AnExceptionThatIsNotAnApiException_IsOther()
    {
        Assert.Equal(SignUpFailureEnum.Other, SignUpFailure.From(new HttpRequestException("down")));
    }
}
