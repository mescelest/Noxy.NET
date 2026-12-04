using Mediator;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRegistrationModeSet(RegistrationModeEnum Mode) : ICommand;
