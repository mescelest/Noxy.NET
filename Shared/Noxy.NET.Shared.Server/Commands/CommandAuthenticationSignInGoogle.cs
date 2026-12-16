using System.Diagnostics.CodeAnalysis;
using System.Text;
using Mediator;

namespace Noxy.NET.Shared.Server.Commands;

public sealed record CommandAuthenticationSignInGoogle(string IdToken, string? InviteCode = null) : ICommand<ResponseAuthentication>
{
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Record ToString pattern requires an instance method; hides the token from logs.")]
    private bool PrintMembers(StringBuilder builder) => false;
}
