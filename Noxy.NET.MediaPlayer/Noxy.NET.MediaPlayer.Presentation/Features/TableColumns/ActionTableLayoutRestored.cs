using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

// A layout read from this device, or the default after a device reset. It is not stored again.
public record ActionTableLayoutRestored(TableKindEnum Table, TableLayout Layout);
