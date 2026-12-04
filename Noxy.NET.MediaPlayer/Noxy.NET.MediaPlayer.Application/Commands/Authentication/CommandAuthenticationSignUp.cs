using System.Diagnostics.CodeAnalysis;
using System.Text;
using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;

namespace Noxy.NET.MediaPlayer.Application.Commands.Authentication;

public sealed record CommandAuthenticationSignUp(string Email, string Password, string? InviteCode = null, string? SetupKey = null) : ICommand<ResponseAuthentication>
{
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Record ToString pattern requires an instance method; hides the token from logs.")]
    private bool PrintMembers(StringBuilder builder) => false;
}
