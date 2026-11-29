using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

// The user changed the columns or a width of a table: it is stored on this device.
public record ActionTableLayoutChanged(TableKindEnum Table, TableLayout Layout);
