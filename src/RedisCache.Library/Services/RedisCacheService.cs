using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RedisCache.Library.Configuration;
using RedisCache.Library.Interfaces;
using RedisCache.Library.Serialization;
using StackExchange.Redis;

namespace RedisCache.Library.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly IConnectionMultiplexer _connection;
    private readonly RedisCacheOptions _options;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        IConnectionMultiplexer connection,
        IOptions<RedisCacheOptions> options,
        ILogger<RedisCacheService> logger)
    {
        _connection = connection;
        _database = connection.GetDatabase();
        _options = options.Value;
        _logger = logger;
    }

    private string BuildKey(string key) => string.IsNullOrEmpty(_options.KeyPrefix)
        ? key
        : $"{_options.KeyPrefix}{key}";

    private TimeSpan GetExpiration(TimeSpan? expiration) =>
        expiration ?? TimeSpan.FromMinutes(_options.DefaultExpirationInMinutes);

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        if (!_options.Enabled) return default;

        try
        {
            var fullKey = BuildKey(key);
            var value = await _database.StringGetAsync(fullKey);

            if (value.IsNullOrEmpty)
            {
                _logger.LogDebug("Cache MISS para chave: {Key}", fullKey);
                return default;
            }

            _logger.LogDebug("Cache HIT para chave: {Key}", fullKey);
            return CacheSerializer.Deserialize<T>(value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter cache para chave: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default)
    {
        if (!_options.Enabled) return;

        try
        {
            var fullKey = BuildKey(key);
            var json = CacheSerializer.Serialize(value);
            await _database.StringSetAsync(fullKey, json, GetExpiration(expiration));
            _logger.LogDebug("Cache SET para chave: {Key}", fullKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao definir cache para chave: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        if (!_options.Enabled) return;

        try
        {
            var fullKey = BuildKey(key);
            await _database.KeyDeleteAsync(fullKey);
            _logger.LogDebug("Cache REMOVE para chave: {Key}", fullKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover cache para chave: {Key}", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefixPattern, CancellationToken ct = default)
    {
        if (!_options.Enabled) return;

        try
        {
            var fullPrefix = BuildKey(prefixPattern);
            var endpoints = _connection.GetEndPoints();

            foreach (var endpoint in endpoints)
            {
                var server = _connection.GetServer(endpoint);
                var keys = server.Keys(pattern: $"{fullPrefix}*").ToArray();

                if (keys.Length > 0)
                {
                    await _database.KeyDeleteAsync(keys);
                    _logger.LogDebug("Cache REMOVE BY PREFIX: {Prefix} ({Count} chaves)", fullPrefix, keys.Length);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover cache por prefixo: {Prefix}", prefixPattern);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken ct = default)
    {
        if (!_options.Enabled) return false;

        try
        {
            return await _database.KeyExistsAsync(BuildKey(key));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao verificar existência da chave: {Key}", key);
            return false;
        }
    }

    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken ct = default)
    {
        var cached = await GetAsync<T>(key, ct);
        if (cached is not null) return cached;

        var value = await factory();
        if (value is not null)
            await SetAsync(key, value, expiration, ct);

        return value;
    }
}