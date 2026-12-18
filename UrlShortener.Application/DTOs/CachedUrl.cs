namespace UrlShortener.Application.DTOs;

public record CachedUrl(
    string OriginalUrl,
    DateTime? ExpiresAt);