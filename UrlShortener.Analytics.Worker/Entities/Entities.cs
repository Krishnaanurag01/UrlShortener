namespace UrlShortener.Analytics.Worker.Entities;

public class UrlClick
{
    public long Id { get; set; }

    public Guid EventId { get; set; }

    public string ShortCode { get; set; } = string.Empty;

    public DateTime ClickedAt { get; set; }

    public DateTime ProcessedAt { get; set; }
}