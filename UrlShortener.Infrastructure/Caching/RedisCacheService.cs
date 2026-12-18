using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using UrlShortener.Application.Interfaces;

namespace UrlShortener.Infrastructure.Caching;

//applied try-catch in all the methods, so that when redis is done my app will fallback to sql server.
public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        IConnectionMultiplexer connection,
        ILogger<RedisCacheService> logger)
    {
        _database = connection.GetDatabase();
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key)
        where T : class
    {
        try
        {
            var value = await _database.StringGetAsync(key);

            if (value.IsNull)
                return null;

            return JsonSerializer.Deserialize<T>(
                value.ToString());
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex,
                "Redis GET failed for {Key}", key);

            return null;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex,
                "Invalid cached data for {Key}", key);

            return null;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan expiration)
        where T : class
    {
        try
        {
            var serializedValue =
                JsonSerializer.Serialize(value);

            await _database.StringSetAsync(
                key,
                serializedValue,
                expiration);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex,
                "Redis SET failed for {Key}", key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _database.KeyDeleteAsync(key);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex,
                "Redis DELETE failed for {Key}", key);

            throw;
        }
    }
}