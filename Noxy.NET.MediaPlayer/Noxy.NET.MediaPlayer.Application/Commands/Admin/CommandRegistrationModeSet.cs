using Mediator;
using Noxy.NET.Shared.Accounts;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRegistrationModeSet(RegistrationModeEnum Mode) : ICommand;
