namespace Noxy.NET.Accounts.API;

/// <summary>A request this server turns down, with the status and the title of the answer.</summary>
public class RefusedException(int status, string title) : Exception(title)
{
    public int Status { get; } = status;

    public static RefusedException Forbidden(string title = "You may not do this.") => new(StatusCodes.Status403Forbidden, title);
    public static RefusedException NotFound(string title) => new(StatusCodes.Status404NotFound, title);
    public static RefusedException Conflict(string title) => new(StatusCodes.Status409Conflict, title);
    public static RefusedException BadRequest(string title) => new(StatusCodes.Status400BadRequest, title);
    public static RefusedException BadGateway(string title) => new(StatusCodes.Status502BadGateway, title);
}
