namespace RedisCache.Library.Configuration;

public class RedisCacheOptions
{
    /// <summary>
    /// String de conexão do Redis. Ex: "localhost:6379" ou "redis:6379,password=123"
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>
    /// Prefixo adicionado a todas as chaves para isolar dados entre APIs.
    /// Ex: "users:", "payments:", "catalog:", "notifications:"
    /// </summary>
    public string KeyPrefix { get; set; } = string.Empty;

    /// <summary>
    /// Tempo de expiração padrão em minutos. Usado quando nenhum TTL é informado.
    /// </summary>
    public int DefaultExpirationInMinutes { get; set; } = 30;

    /// <summary>
    /// Habilita ou desabilita o cache globalmente (útil para testes).
    /// </summary>
    public bool Enabled { get; set; } = true;
}