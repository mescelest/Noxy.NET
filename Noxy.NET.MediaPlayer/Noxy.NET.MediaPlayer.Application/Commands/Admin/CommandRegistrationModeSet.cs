using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRegistrationModeSet(RegistrationModeEnum Mode) : ICommand;
