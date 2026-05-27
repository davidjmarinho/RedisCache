using Microsoft.Extensions.DependencyInjection;
using RedisCache.Library.Configuration;
using RedisCache.Library.Interfaces;
using RedisCache.Library.Services;
using StackExchange.Redis;

namespace RedisCache.Library.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        Action<RedisCacheOptions> setupAction)
    {
        var options = new RedisCacheOptions();
        setupAction(options);

        // Registra as options via IOptions<T>
        services.Configure(setupAction);

        // Conexão singleton com o Redis
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var configOptions = ConfigurationOptions.Parse(options.ConnectionString);
            configOptions.AbortOnConnectFail = false; // resiliência
            return ConnectionMultiplexer.Connect(configOptions);
        });

        // Serviço de cache como singleton (thread-safe)
        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }
}