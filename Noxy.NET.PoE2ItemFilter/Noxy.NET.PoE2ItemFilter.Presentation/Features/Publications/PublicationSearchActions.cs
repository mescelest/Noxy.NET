using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

public record SearchAction(PublicationSearch Search);
public record SearchedAction(int Number, PublicationSearchResult Result);
public record SearchFailedAction(int Number, string Message);
public record OpenPublicationAction(Guid ID);
public record PublicationOpenedAction(OpenedPublication Opened);
public record OpenFailedAction(Guid ID, string Message);
public record ClosePublicationAction;
public record CopyPublicationAction(Guid ID);
public record CopiedAction(PublishedPackage Package);
public record GetBackAction(Guid ID);
public record RestorePreviewedAction(RestorePreview Preview);
public record AcceptRestoreAction;
public record DismissRestoreAction;
public record RestoredAction(PublishedPackage Package, string Hash);
