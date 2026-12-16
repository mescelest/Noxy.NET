namespace Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

// The publication is set only when it was published.
public record PublicationPublishResult(PublicationPublishStatusEnum Status, PublicationInfo? Publication);
