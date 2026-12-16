using System.Net;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class ApiExceptionGatewayTest
{
    // What a proxy answers while the server behind it is down: its own page, not problem details.
    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task AGatewayError_SaysTheServerCannotBeReached(HttpStatusCode status)
    {
        using HttpResponseMessage response = new(status);
        response.Content = new StringContent("<html>502</html>");

        ApiException exception = await response.ToApiException(TestContext.Current.CancellationToken);

        Assert.Equal(PresentationTexts.ActionMessageOffline, exception.ToActionMessage());
        Assert.Equal(status, exception.Status);
    }

    [Fact]
    public async Task AnyOtherErrorWithoutATitle_NamesItsStatus()
    {
        using HttpResponseMessage response = new(HttpStatusCode.InternalServerError);
        response.Content = new StringContent(string.Empty);

        ApiException exception = await response.ToApiException(TestContext.Current.CancellationToken);

        Assert.Equal("The request failed (500).", exception.Title);
    }
}
