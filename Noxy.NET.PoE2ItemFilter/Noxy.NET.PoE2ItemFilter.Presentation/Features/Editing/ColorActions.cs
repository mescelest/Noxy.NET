using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

public record AddColorAction(FilterColorTypeEnum Type);
public record RenameColorAction(FilterColorTypeEnum Type, Guid ColorID, string Name);
public record SetColorValueAction(FilterColorTypeEnum Type, Guid ColorID, int Red, int Green, int Blue, int Alpha);
public record CloneColorAction(FilterColorTypeEnum Type, Guid ColorID);
public record RemoveColorAction(FilterColorTypeEnum Type, Guid ColorID);
