namespace UrlShortener.Domain.Entities;

public class ShortUrl
{
    public long Id { get; set; }

    public string ShortCode { get; set; } = string.Empty;

    public string OriginalUrl { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ExpiresAt { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsExpired()
    {
        return ExpiresAt.HasValue
            && ExpiresAt.Value <= DateTime.UtcNow;
    }

    public bool CanRedirect()
    {
        return IsActive && !IsExpired();
    }
}