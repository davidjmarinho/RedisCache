using System;

namespace RedisCache.Library.Interfaces;

public interface ICacheService
{
    /// <summary>
    /// Obtém um valor do cache. Retorna default(T) se a chave não existir.
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

    /// <summary>
    /// Armazena um valor no cache com expiração opcional.
    /// Se expiration for null, usa o DefaultExpirationInMinutes da configuração.
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default);

    /// <summary>
    /// Remove uma chave do cache.
    /// </summary>
    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>
    /// Remove todas as chaves que começam com o padrão informado.
    /// Ex: RemoveByPrefixAsync("produto:") remove "produto:1", "produto:2", etc.
    /// </summary>
    Task RemoveByPrefixAsync(string prefixPattern, CancellationToken ct = default);

    /// <summary>
    /// Verifica se uma chave existe no cache.
    /// </summary>
    Task<bool> ExistsAsync(string key, CancellationToken ct = default);

    /// <summary>
    /// Obtém o valor do cache. Se não existir, executa a factory, armazena o resultado e retorna.
    /// </summary>
    Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken ct = default);
}