using System.Net;
using System.Text.Json;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class HttpResponseMessageExtension
{
    private const string TitleProperty = "title";
    private const string CodeProperty = "code";

    // The Retry-After header, as a number of seconds or as a date; null when there is none or it is already past.
    private static TimeSpan? RetryAfterOf(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter is not { } header) return null;

        TimeSpan? wait = header.Delta ?? (header.Date is { } date ? date - DateTimeOffset.UtcNow : null);

        return wait is { } value && value > TimeSpan.Zero ? value : null;
    }

    // What a proxy answers when the server behind it is down: to the user that is a server that cannot be reached.
    private static string FallbackTitleOf(HttpStatusCode status)
    {
        return status is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout
            ? PresentationTexts.ActionMessageOffline
            : $"The request failed ({(int)status}).";
    }

    extension(HttpResponseMessage response)
    {
        // The status and the problem details title the server sent. Anything else in the body is never put in the exception: it could hold a page or a token.
        public async Task<ApiException> ToApiException(CancellationToken cancellationToken = default)
        {
            string? title = null;
            string? code = null;
            try
            {
                await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
                using JsonDocument problem = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
                if (problem.RootElement.ValueKind == JsonValueKind.Object && problem.RootElement.TryGetProperty(TitleProperty, out JsonElement element) && element.ValueKind == JsonValueKind.String)
                {
                    title = element.GetString();
                }

                if (problem.RootElement.ValueKind == JsonValueKind.Object && problem.RootElement.TryGetProperty(CodeProperty, out JsonElement codeElement) && codeElement.ValueKind == JsonValueKind.String)
                {
                    code = codeElement.GetString();
                }
            }
            catch (JsonException)
            {
                // Not problem details: the generic title below is used.
            }

            return new(response.StatusCode, string.IsNullOrWhiteSpace(title) ? FallbackTitleOf(response.StatusCode) : title, RetryAfterOf(response), code);
        }
    }
}
