using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UrlShortener.Application.DTOs;
using UrlShortener.Application.Interfaces;
using UrlShortener.Application.Options;
using UrlShortener.Contracts.Events;
using UrlShortener.Contracts;
using UrlShortener.Domain.Entities;

namespace UrlShortener.Application.Services;

public class UrlService : IUrlService
{
    private readonly IUrlRepository _repository;
    private readonly IShortCodeGenerator _shortCodeGenerator;
    private readonly UrlShortenerOptions _options;
    private readonly ICacheService _cacheService;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<UrlService> _logger;

    public UrlService(
        IUrlRepository repository,
        IShortCodeGenerator shortCodeGenerator,
        IOptions<UrlShortenerOptions> options,
        ICacheService cacheService,
        IEventPublisher eventPublisher,
    ILogger<UrlService> logger)
    {
        _repository = repository;
        _shortCodeGenerator = shortCodeGenerator;
        _options = options.Value;
        _cacheService = cacheService;
        _publisher = eventPublisher;
        _logger = logger;
    }

    public async Task<CreateShortUrlResponse> CreateAsync(
        CreateShortUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate original URL
        if (!IsValidUrl(request.OriginalUrl)
            || request.OriginalUrl.Length > 2048)
        {
            throw new ArgumentException(
                "Please provide a valid HTTP or HTTPS URL.");
        }

        // 2. Validate expiration
        var now = DateTime.UtcNow;

        if (request.ExpiresAt.HasValue &&
            (request.ExpiresAt.Value.Kind != DateTimeKind.Utc ||
             request.ExpiresAt.Value <= now))
        {
            throw new ArgumentException(
                "Expiration must be a future UTC timestamp.");
        }

        // 3. Generate unique numeric ID
        var id = await _repository.GetNextIdAsync(
            cancellationToken);

        // 4. Generate Base62 short code
        var shortCode = _shortCodeGenerator.Encode(id);

        // 5. Create domain entity
        var shortUrl = new ShortUrl
        {
            Id = id,
            ShortCode = shortCode,
            OriginalUrl = request.OriginalUrl,
            CreatedAt = now,
            ExpiresAt = request.ExpiresAt,
            IsActive = true
        };

        // 6. Persist entity
        await _repository.AddAsync(
            shortUrl,
            cancellationToken);

        // 7. Return response DTO
        return new CreateShortUrlResponse
        {
            Id = shortUrl.Id,
            ShortCode = shortUrl.ShortCode,
            OriginalUrl = shortUrl.OriginalUrl,
            CreatedAt = shortUrl.CreatedAt,
            ExpiresAt = shortUrl.ExpiresAt,
            ShortUrl =
                $"{_options.BaseUrl.TrimEnd('/')}/{shortCode}"
        };
    }

    private static bool IsValidUrl(string url)
    {
        return Uri.TryCreate(
                   url,
                   UriKind.Absolute,
                   out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp
                   || uri.Scheme == Uri.UriSchemeHttps)
               && !string.IsNullOrWhiteSpace(uri.Host);
    }

    public async Task<string?> GetOriginalUrlAsync(
    string shortCode,
    CancellationToken cancellationToken = default)
    {
        // Validate short code
        if (string.IsNullOrWhiteSpace(shortCode)
            || shortCode.Length > 16)
        {
            return null;
        }

        // now we'll first check if the entry exists in our redis cache or not, this is cache-aside pattern!
        // 1. Check Redis

        var cacheKey = $"url:{shortCode}";
        var cachedUrl = await _cacheService
            .GetAsync<CachedUrl>(cacheKey);

        if (cachedUrl is not null)
        {
            if (cachedUrl.ExpiresAt is null ||
                cachedUrl.ExpiresAt > DateTime.UtcNow)
            {
                await PublishClickEventAsync(shortCode, cancellationToken);
                return cachedUrl.OriginalUrl;
            }

            return null;
        }

        // 2. Retrieve record from database
        var shortUrl = await _repository.GetByCodeAsync(
            shortCode,
            cancellationToken);

        // 3. Check if record exists
        if (shortUrl is null)
            return null;

        // 4. Check if URL is active
        if (!shortUrl.IsActive)
            return null;

        // 5. Check if URL has expired
        if (shortUrl.ExpiresAt.HasValue &&
            shortUrl.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return null;
        }

        // 6. Calculate cache expiration
        var ttl = TimeSpan.FromMinutes(Random.Shared.Next(55,66)); // storing cache for 55 min to 65 min (this adds jitterness which helps in removing cache avalanche)

        if (shortUrl.ExpiresAt.HasValue)
        {
            var remainingTime =
                shortUrl.ExpiresAt.Value - DateTime.UtcNow;

            if (remainingTime < ttl) // if the db entry expire time is lesser then we'll sync it
                ttl = remainingTime;
        }

        // 7. Populate Redis
        var cacheEntry = new CachedUrl(
            shortUrl.OriginalUrl,
            shortUrl.ExpiresAt);

        await _cacheService.SetAsync(
            cacheKey,
            cacheEntry,
            ttl);

        await PublishClickEventAsync(
            shortCode,
            cancellationToken);

        // 6. Return original URL
        return shortUrl.OriginalUrl;
    }

    public async Task<bool> DeactivateAsync(
    string shortCode,
    CancellationToken cancellationToken = default)
    {
        // 1. Update SQL Server
        var updated = await _repository.DeactivateAsync(
            shortCode,
            cancellationToken);

        if (!updated)
            return false;

        // 2. Invalidate Redis
        await _cacheService.RemoveAsync(
            $"url:{shortCode}");

        return true;
    }

    private async Task PublishClickEventAsync(
    string shortCode,
    CancellationToken cancellationToken)
    {
        var message = new UrlClickedEvent(
            EventId: Guid.NewGuid(), // this helps with idempotency
            ShortCode: shortCode,
            ClickedAt: DateTime.UtcNow);

        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeoutCts.CancelAfter(TimeSpan.FromSeconds(2));

        try
        {
            await _publisher.PublishAsync(
                message,
                MessagingConstants.UrlClickedRoutingKey,
                timeoutCts.Token);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Failed to publish click event for {ShortCode}",
                shortCode);
        }
    }
}