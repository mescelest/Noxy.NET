namespace Noxy.NET.MediaPlayer.Presentation.Enums;

public enum SessionJoinDecisionEnum
{
    // The device stays in no session.
    Stay,

    // The device joins the one session that can be joined, without asking.
    JoinOne,

    // The device asks which session to join, or whether to stay alone.
    Prompt
}
