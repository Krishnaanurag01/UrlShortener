namespace UrlShortener.Contracts.Events;

public record UrlClickedEvent(
    Guid EventId,
    string ShortCode,
    DateTime ClickedAt);