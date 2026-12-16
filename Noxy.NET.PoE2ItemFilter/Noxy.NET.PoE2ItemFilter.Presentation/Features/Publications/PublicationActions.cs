using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

// Asks the server how the linked publications stand.
public record PublicationCheckAction;
public record PublicationCheckedAction(IReadOnlyList<Guid> AskedIDList, IReadOnlyList<PublicationInfo> List);

public record PublishDialogAction;
public record PublisherNameLoadedAction(string? Name);

// The publisher name is given the first time.
public record PublishAction(LibraryItemKindEnum Kind, Guid ID, string? NewPublisherName);
public record PublishedAction(PublicationInfo Info, PublishedPackage Package, string Hash);

public record SubscribeAction(Guid PublicationID);
public record SubscribedAction(PublishedPackage Package, string Hash);

public record UpdatePreviewAction(Guid LinkID);
public record UpdatePreviewedAction(UpdatePreview Preview);
public record UpdateDismissAction;
public record UpdateAcceptAction;
public record UpdateAcceptedAction(Guid LinkID, PublishedPackage Package, string Hash);

public record ForkAction(Guid LinkID);
public record RemoveSubscriptionAction(Guid LinkID);

public record UnpublishAction(Guid PublicationID);
public record UnpublishedAction(Guid PublicationID);

public record PublicationFailedAction(string Message);
