using Noxy.NET.MediaPlayer.Application.Commands.Admin;

namespace Noxy.NET.MediaPlayer.Application.Requests.Admin;

public class RequestGenreSuggestionSet
{
    public bool IsEnabled { get; set; }

    public CommandGenreSuggestionSet ToCommand()
    {
        return new(IsEnabled);
    }
}
