using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.API;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.Shared.Server.Exceptions;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class ApiExceptionHandlerRegistrationTest
{
    private static async Task<(int Status, string? Code)> Handle(Exception exception)
    {
        ServiceCollection services = new();
        services.AddOptions();
        services.AddProblemDetails();
        await using ServiceProvider provider = services.BuildServiceProvider();
        DefaultHttpContext context = new() { RequestServices = provider };
        context.Response.Body = new MemoryStream();
        ApiExceptionHandler handler = new(provider.GetRequiredService<IProblemDetailsService>());

        bool handled = await handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        context.Response.Body.Position = 0;
        using JsonDocument body = await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        string? code = body.RootElement.TryGetProperty(ApiConstants.ErrorCodeKey, out JsonElement element) ? element.GetString() : null;
        return (context.Response.StatusCode, code);
    }

    [Fact]
    public async Task InviteRequired_Is403_WithItsCode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, ApiConstants.ErrorCodeInviteRequired), await Handle(new InviteRequiredException()));
    }

    [Fact]
    public async Task InvalidInvite_Is403_WithItsCode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, ApiConstants.ErrorCodeInviteInvalid), await Handle(new InvalidInviteException()));
    }

    [Fact]
    public async Task RegistrationClosed_Is403_WithItsCode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, ApiConstants.ErrorCodeRegistrationClosed), await Handle(new RegistrationClosedException()));
    }

    [Fact]
    public async Task AccountBanned_Is403_WithItsCode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, ApiConstants.ErrorCodeAccountBanned), await Handle(new AccountBannedException()));
    }

    [Fact]
    public async Task SetupKeyRequired_Is403_WithItsCode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, ApiConstants.ErrorCodeSetupKeyInvalid), await Handle(new SetupKeyRequiredException()));
    }

    [Fact]
    public async Task Forbidden_Is403_WithoutACode()
    {
        Assert.Equal((StatusCodes.Status403Forbidden, (string?)null), await Handle(new ForbiddenException("No.")));
    }

    [Theory]
    [InlineData(typeof(RoleNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(UserNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(InviteNotFoundException), StatusCodes.Status404NotFound)]
    [InlineData(typeof(RoleInUseException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(RoleNameInUseException), StatusCodes.Status409Conflict)]
    [InlineData(typeof(InvalidInviteExpiryException), StatusCodes.Status400BadRequest)]
    public async Task OtherNewExceptions_AreMappedToTheirStatus(Type type, int status)
    {
        Exception exception = (Exception)Activator.CreateInstance(type)!;

        Assert.Equal(status, (await Handle(exception)).Status);
    }

    [Fact]
    public async Task InvalidRoleOperation_Is400()
    {
        Assert.Equal(StatusCodes.Status400BadRequest, (await Handle(new InvalidRoleOperationException("Not allowed."))).Status);
    }
}
