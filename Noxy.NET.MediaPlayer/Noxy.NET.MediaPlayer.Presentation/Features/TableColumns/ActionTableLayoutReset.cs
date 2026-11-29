using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

// The user reset the columns of a table: its layout is the default and the stored one is removed.
public record ActionTableLayoutReset(TableKindEnum Table);
