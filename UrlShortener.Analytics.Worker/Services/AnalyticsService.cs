using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using UrlShortener.Contracts.Events;
using UrlShortener.Analytics.Worker.Entities;
using UrlShortener.Analytics.Worker.Persistence;

namespace UrlShortener.Analytics.Worker.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly AnalyticsDbContext _context;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(
        AnalyticsDbContext context,
        ILogger<AnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task RecordClickAsync(
        UrlClickedEvent message,
        CancellationToken cancellationToken = default)
    {
        var click = new UrlClick
        {
            EventId = message.EventId,
            ShortCode = message.ShortCode,
            ClickedAt = message.ClickedAt,
            ProcessedAt = DateTime.UtcNow
        };

        _context.UrlClicks.Add(click);

        try
        {
            await _context.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sqlEx
                && sqlEx.Number is 2601 or 2627)
        {
            _context.Entry(click).State =
                EntityState.Detached;

            var alreadyProcessed =
                await _context.UrlClicks.AnyAsync(
                    x => x.EventId == message.EventId,
                    cancellationToken);

            if (!alreadyProcessed)
                throw;

            _logger.LogInformation(
                "Duplicate event {EventId} ignored.",
                message.EventId);
        }
    }
}