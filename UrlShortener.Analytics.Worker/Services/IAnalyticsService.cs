using UrlShortener.Contracts.Events;

namespace UrlShortener.Analytics.Worker.Services;

public interface IAnalyticsService
{
    Task RecordClickAsync(
        UrlClickedEvent message,
        CancellationToken cancellationToken = default);
}