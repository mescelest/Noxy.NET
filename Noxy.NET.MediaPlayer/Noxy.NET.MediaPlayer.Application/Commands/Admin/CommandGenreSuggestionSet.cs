using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandGenreSuggestionSet(bool IsEnabled) : ICommand;
