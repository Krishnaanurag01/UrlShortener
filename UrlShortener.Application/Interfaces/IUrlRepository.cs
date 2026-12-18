using UrlShortener.Domain.Entities;

namespace UrlShortener.Application.Interfaces;

public interface IUrlRepository
{
    Task<long> GetNextIdAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ShortUrl shortUrl,
        CancellationToken cancellationToken = default);

    Task<ShortUrl?> GetByCodeAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    Task<bool> DeactivateAsync(
    string shortCode,
    CancellationToken cancellationToken = default);
}