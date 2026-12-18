using Microsoft.EntityFrameworkCore;
using UrlShortener.Application.Interfaces;
using UrlShortener.Domain.Entities;
using UrlShortener.Infrastructure.Persistence;

namespace UrlShortener.Infrastructure.Repositories;

public class SqlUrlRepository(
    UrlShortenerDbContext context) : IUrlRepository
{
    private readonly UrlShortenerDbContext _context = context;

    public async Task<long> GetNextIdAsync(
        CancellationToken cancellationToken = default)
    {
        var ids = await _context.Database
            .SqlQueryRaw<long>(
                "SELECT NEXT VALUE FOR dbo.UrlIdSequence AS Value")
            .ToListAsync(cancellationToken);

        return ids.Single();
    }

    public async Task AddAsync(
        ShortUrl shortUrl,
        CancellationToken cancellationToken = default)
    {
        _context.ShortUrls.Add(shortUrl);

        await _context.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<ShortUrl?> GetByCodeAsync(
        string shortCode,
        CancellationToken cancellationToken = default)
    {
        return await _context.ShortUrls
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.ShortCode == shortCode,
                cancellationToken);
    }

    public async Task<bool> DeactivateAsync(
    string shortCode,
    CancellationToken cancellationToken = default)
    {
        var affectedRows = await _context.ShortUrls
            .Where(x => x.ShortCode == shortCode)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.IsActive, false),
                cancellationToken);

        return affectedRows > 0;
    }
}