using System.Net;
using Noxy.NET.MediaPlayer.Presentation.Declarations;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ApiExceptionTest
{
    [Fact]
    public async Task ApiException_ReadsTheCodeFromTheProblemDetails()
    {
        using HttpResponseMessage response = FakeHttpMessageHandler.Problem(HttpStatusCode.Forbidden, "An invite is needed to sign up.", ApiErrorCodes.InviteRequired);

        ApiException exception = await response.ToApiException(TestContext.Current.CancellationToken);

        Assert.Equal(ApiErrorCodes.InviteRequired, exception.Code);
    }

    [Fact]
    public async Task ApiException_HasNoCode_WhenTheServerSentNone()
    {
        using HttpResponseMessage response = FakeHttpMessageHandler.Problem(HttpStatusCode.Forbidden, "Nope.");

        ApiException exception = await response.ToApiException(TestContext.Current.CancellationToken);

        Assert.Null(exception.Code);
    }

    [Theory]
    [InlineData(ApiErrorCodes.InviteRequired, true, false, false, false, false)]
    [InlineData(ApiErrorCodes.InviteInvalid, false, true, false, false, false)]
    [InlineData(ApiErrorCodes.SetupKeyInvalid, false, false, true, false, false)]
    [InlineData(ApiErrorCodes.RegistrationClosed, false, false, false, true, false)]
    [InlineData(ApiErrorCodes.AccountBanned, false, false, false, false, true)]
    [InlineData("something-else", false, false, false, false, false)]
    [InlineData(null, false, false, false, false, false)]
    public void TheHelpers_AreTrueOnlyForTheirOwnCode(string? code, bool inviteRequired, bool inviteInvalid, bool setupKeyInvalid, bool registrationClosed, bool accountBanned)
    {
        ApiException exception = new(HttpStatusCode.Forbidden, "Title", null, code);

        Assert.Equal(inviteRequired, exception.IsInviteRequired);
        Assert.Equal(inviteInvalid, exception.IsInviteInvalid);
        Assert.Equal(setupKeyInvalid, exception.IsSetupKeyInvalid);
        Assert.Equal(registrationClosed, exception.IsRegistrationClosed);
        Assert.Equal(accountBanned, exception.IsAccountBanned);
    }
}
