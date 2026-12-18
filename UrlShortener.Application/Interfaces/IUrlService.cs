using UrlShortener.Application.DTOs;

namespace UrlShortener.Application.Interfaces;

public interface IUrlService
{
    Task<CreateShortUrlResponse> CreateAsync(
        CreateShortUrlRequest request,
        CancellationToken cancellationToken = default);

    Task<string?> GetOriginalUrlAsync(
        string shortCode,
        CancellationToken cancellationToken = default);

    Task<bool> DeactivateAsync(
    string shortCode,
    CancellationToken cancellationToken = default);
}