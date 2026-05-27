# FCGLibCache

Biblioteca de cache distribuído com Redis para APIs .NET.

## Instalação

```bash
dotnet add package FCGLibCache
```

## Configuração

```csharp
using RedisCache.Library.Extensions;

builder.Services.AddRedisCache(options =>
{
    options.ConnectionString = "localhost:6379";
    options.KeyPrefix = "myapi:";
    options.DefaultExpirationInMinutes = 30;
    options.Enabled = true;
});
```

## Uso

```csharp
public class MyController : ControllerBase
{
    private readonly ICacheService _cache;

    public MyController(ICacheService cache) => _cache = cache;

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var item = await _cache.GetOrSetAsync(
            key: $"item:{id}",
            factory: () => _repo.GetByIdAsync(id),
            expiration: TimeSpan.FromMinutes(15));

        return item is not null ? Ok(item) : NotFound();
    }
}
```

## Métodos disponíveis (`ICacheService`)

| Método | Descrição |
|---|---|
| `GetAsync<T>` | Retorna o valor do cache ou `default` |
| `SetAsync<T>` | Armazena um valor com expiração opcional |
| `RemoveAsync` | Remove uma chave |
| `RemoveByPrefixAsync` | Remove chaves por prefixo |
| `ExistsAsync` | Verifica se a chave existe |
| `GetOrSetAsync<T>` | Obtém do cache ou executa factory e armazena |

## Autor

FCG Tech
