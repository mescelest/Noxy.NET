using System.Net;

namespace Noxy.NET.MediaPlayer.Presentation.Exceptions;

public class ApiException(HttpStatusCode status, string title, TimeSpan? retryAfter = null) : Exception(title)
{
    public HttpStatusCode Status { get; } = status;
    public string Title { get; } = title;

    // How long the server asked the caller to wait before trying again (its Retry-After header); null when it did not say.
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
