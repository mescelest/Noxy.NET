namespace Noxy.NET.Accounts.API.Services;

/// <summary>Has a service delete what it holds about a person.</summary>
public class AppDataService(AppCatalog catalog, IHttpClientFactory factoryHttpClient, ILogger<AppDataService> logger)
{
    public const string ClientName = "AppData";

    /// <summary>True only when the service says it is done.</summary>
    public async Task<bool> Delete(string appKey, Guid userID, CancellationToken cancellationToken)
    {
        ConfigApp? app = catalog.Find(appKey);
        if (app is null || app.Address.Length == 0) return false;

        using HttpRequestMessage request = new(HttpMethod.Delete, $"{app.Address.TrimEnd('/')}/AccountData/{userID}");
        request.Headers.Add(AppSecret.Header, app.Secret);

        try
        {
            using HttpResponseMessage response = await factoryHttpClient.CreateClient(ClientName).SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode) logger.LogError("{App} answered {Status} when asked to delete the data of {UserID}.", appKey, (int)response.StatusCode, userID);

            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "{App} could not be asked to delete the data of {UserID}.", appKey, userID);

            return false;
        }
    }
}
