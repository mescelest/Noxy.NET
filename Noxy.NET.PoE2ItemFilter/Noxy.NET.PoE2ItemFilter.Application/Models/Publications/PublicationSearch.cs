using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// What publications are asked for: those whose name holds the text, of one kind or any, of everyone or only one's own. Pages count from 0.
public record PublicationSearch(string Text, LibraryItemKindEnum? Kind, bool IsMine, int Page);
