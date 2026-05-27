# 📦 FCGLibCache — Biblioteca de Cache Distribuído do FCG Games

> **NuGet Package:** `FCGLibCache` v1.0.1  
> **Runtime:** .NET 8.0  
> **Dependência Principal:** StackExchange.Redis 2.8.16  
> **Licença:** MIT

---

## 🎯 Objetivo

A **FCGLibCache** é a biblioteca compartilhada de cache distribuído do ecossistema **FCG Games**. Ela encapsula toda a comunicação com o **Redis**, oferecendo uma interface simples e resiliente (`ICacheService`) que é consumida por todos os microsserviços da plataforma.

### Por que ela existe?

| Problema | Solução |
|----------|---------|
| Cada API implementava sua própria lógica de cache | Biblioteca centralizada com contrato único |
| Conexões Redis sem tratamento de falhas | Resiliência embutida — erros são capturados e logados, nunca propagados |
| Chaves de cache sem padronização | Prefixo automático por serviço (`users:`, `catalog:`) |
| TTL inconsistente entre serviços | Expiração configurável com fallback padrão (30 min) |
| Dificuldade para desabilitar cache em testes | Flag `Enabled` — desativa o cache sem mudar código |

---

## 🏗️ Arquitetura

```
┌─────────────────────────────────────────────────────┐
│                   FCGLibCache                       │
│                                                     │
│  ┌──────────────┐    ┌───────────────────────────┐  │
│  │ ICacheService │◄───│   RedisCacheService       │  │
│  │  (Interface)  │    │   (Implementação)         │  │
│  └──────────────┘    └──────────┬────────────────┘  │
│                                 │                    │
│  ┌──────────────────┐   ┌──────┴──────────────┐    │
│  │ RedisCacheOptions │   │  CacheSerializer    │    │
│  │  (Configuração)   │   │  (System.Text.Json) │    │
│  └──────────────────┘   └─────────────────────┘    │
│                                                     │
│  ┌──────────────────────────────────────────────┐   │
│  │  ServiceCollectionExtensions (.AddRedisCache) │   │
│  └──────────────────────────────────────────────┘   │
└──────────────────────────┬──────────────────────────┘
                           │
                    ┌──────▼──────┐
                    │  Redis 7    │
                    │  (Alpine)   │
                    └─────────────┘
```

---

## 📋 Interface `ICacheService`

A interface define **6 métodos assíncronos** (todos com suporte a `CancellationToken`) que cobrem todas as operações de cache:

```csharp
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default);

    Task RemoveAsync(string key, CancellationToken ct = default);

    Task RemoveByPrefixAsync(string prefixPattern, CancellationToken ct = default);

    Task<bool> ExistsAsync(string key, CancellationToken ct = default);

    Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken ct = default);
}
```

### Detalhamento dos Métodos

| Método | Descrição | Retorno em Falha |
|--------|-----------|------------------|
| `GetAsync<T>` | Deserializa o valor armazenado para o tipo `T` | `default(T)` |
| `SetAsync<T>` | Serializa com `CacheSerializer` e grava com TTL | Sem exceção |
| `RemoveAsync` | Remove exatamente uma chave (com prefixo) | Sem exceção |
| `RemoveByPrefixAsync` | Usa `SCAN` do Redis para encontrar e remover chaves por padrão | Sem exceção |
| `ExistsAsync` | Retorna `true/false` sem deserializar o valor | `false` |
| `GetOrSetAsync<T>` | Padrão Cache-Aside automático — retorna cache ou executa a factory | Resultado da factory |

---

## ⚙️ Configuração — `RedisCacheOptions`

```csharp
public class RedisCacheOptions
{
    public string ConnectionString { get; set; } = "localhost:6379";
    public string KeyPrefix { get; set; } = string.Empty;
    public int DefaultExpirationInMinutes { get; set; } = 30;
    public bool Enabled { get; set; } = true;
}
```

| Propriedade | Descrição | Padrão |
|-------------|-----------|--------|
| `ConnectionString` | String de conexão Redis (`host:port,password=...`) | `localhost:6379` |
| `KeyPrefix` | Prefixo adicionado automaticamente a todas as chaves | `""` (vazio) |
| `DefaultExpirationInMinutes` | TTL padrão quando nenhuma expiração é informada | `30` |
| `Enabled` | Se `false`, todas as operações retornam imediatamente (no-op) | `true` |

---

## 🔌 Registro via Injeção de Dependência

A biblioteca fornece o extension method `AddRedisCache` para configuração com uma única linha:

```csharp
builder.Services.AddRedisCache(options =>
{
    options.ConnectionString = "redis:6379,password=redis@123,abortConnect=false";
    options.KeyPrefix = "users:";
    options.DefaultExpirationInMinutes = 30;
    options.Enabled = true;
});
```

### O que o `AddRedisCache` registra internamente:

| Registro | Lifetime | Detalhe |
|----------|----------|---------|
| `RedisCacheOptions` | Singleton | Configurações via `IOptions<T>` |
| `IConnectionMultiplexer` | Singleton | Conexão Redis com `AbortOnConnectFail = false` |
| `ICacheService` → `RedisCacheService` | Singleton | Thread-safe, reutiliza a conexão |

---

## 🚀 Como Instalar

```bash
dotnet add package FCGLibCache --version 1.0.1
```

Ou no `.csproj`:

```xml
<PackageReference Include="FCGLibCache" Version="1.0.1" />
```

---

## 🎮 Exemplos de Uso

### Busca com Cache (Cache-Aside Manual)

```csharp
group.MapGet("/{id:guid}", async (Guid id, IRepository repo, ICacheService cacheService) =>
{
    var cacheKey = $"item:{id}";
    var cached = await cacheService.GetAsync<ItemDto>(cacheKey);

    if (cached is not null)
        return Results.Ok(cached);

    var item = await repo.GetByIdAsync(id);
    if (item is null) return Results.NotFound();

    await cacheService.SetAsync(cacheKey, item, TimeSpan.FromMinutes(10));
    return Results.Ok(item);
});
```

### Cache-Aside Automático com `GetOrSetAsync`

```csharp
var item = await cacheService.GetOrSetAsync(
    key: $"item:{id}",
    factory: () => repo.GetByIdAsync(id),
    expiration: TimeSpan.FromMinutes(15));
```

### Invalidação de Cache

```csharp
// Remover item específico
await cacheService.RemoveAsync($"item:{id}");

// Remover todas as chaves com prefixo
await cacheService.RemoveByPrefixAsync("items:");
```

---

## 🔑 Estratégia de Chaves no Redis

O `RedisCacheService` constrói chaves automaticamente com o formato:

```
{KeyPrefix}{key}
```

### Exemplos:

| Serviço | KeyPrefix | Chave Lógica | Chave no Redis |
|---------|-----------|-------------|----------------|
| UsersAPI | `users:` | `user:abc-123` | `users:user:abc-123` |
| CatalogAPI | `catalog:` | `games:all` | `catalog:games:all` |
| CatalogAPI | `catalog:` | `games:xyz` | `catalog:games:xyz` |

---

## 🛡️ Resiliência e Tratamento de Erros

A biblioteca foi projetada para **nunca derrubar a aplicação** por falha no Redis:

```
┌──────────┐     ┌─────────────────┐     ┌───────┐
│   API    │────▶│ RedisCacheService│────▶│ Redis │
│          │     │                  │     │       │
│          │◄────│  try/catch em    │◄────│       │
│          │     │  TODOS métodos   │     │       │
│          │     │                  │     │       │
│  continua│     │  LogError()      │     │ FAIL  │
│  normal  │     │  return default  │     │  ✗    │
└──────────┘     └─────────────────┘     └───────┘
```

- Todas as operações estão dentro de `try/catch`
- Erros são logados via `ILogger<RedisCacheService>` (nível `Error`)
- Retornos padrão: `default(T)` para Get, `false` para Exists
- A API continua respondendo normalmente — apenas sem cache
- Flag `Enabled = false` transforma todo o serviço em no-op

---

## 📐 Serialização

A classe `CacheSerializer` utiliza **System.Text.Json** com as seguintes configurações:

| Configuração | Valor |
|-------------|-------|
| `PropertyNamingPolicy` | `CamelCase` |
| `PropertyNameCaseInsensitive` | `true` |
| `WriteIndented` | `false` |

Isso garante compatibilidade com APIs que retornam JSON em camelCase (padrão ASP.NET Core) e serialização compacta para otimizar o armazenamento no Redis.

---

## 📁 Estrutura do Projeto

```
RedisCache.Library/
├── RedisCache.Library.csproj           # PackageId=FCGLibCache, v1.0.1
├── Interfaces/
│   └── ICacheService.cs                # Contrato com 6 métodos
├── Services/
│   └── RedisCacheService.cs            # Implementação completa
├── Configuration/
│   └── RedisCacheOptions.cs            # 4 propriedades configuráveis
├── Extensions/
│   └── ServiceCollectionExtensions.cs  # AddRedisCache()
└── Serialization/
    └── CacheSerializer.cs              # System.Text.Json wrapper
```

---

## 📦 Dependências

| Pacote | Versão |
|--------|--------|
| `StackExchange.Redis` | 2.8.16 |
| `System.Text.Json` | 8.0.5 |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 8.0.2 |
| `Microsoft.Extensions.Options` | 8.0.2 |
| `Microsoft.Extensions.Logging.Abstractions` | 8.0.2 |

---

## 📝 Resumo

A **FCGLibCache** é o componente de infraestrutura que viabiliza o cache distribuído em toda a plataforma FCG Games. Com uma interface limpa de 6 métodos, resiliência total a falhas do Redis, prefixação automática de chaves e configuração por injeção de dependência, ela permite que qualquer microsserviço adicione cache Redis com **3 linhas de configuração** e zero risco de indisponibilidade por falha no cache.

| Métrica | Valor |
|---------|-------|
| Métodos disponíveis | 6 |
| Overhead de integração | ~3 linhas de config |
| Versão atual | 1.0.1 |
| Target Framework | .NET 8.0 |

---

## 📚 Documentação Adicional

- [Criação e Implementação](docs/CRIACAO_E_IMPLEMENTACAO.md)
- [Especificação da Lib de Cache](docs/ESPECIFICACAO_LIB_CACHE.md)
- [Publicação e Uso](docs/PUBLICACAO_E_USO.md)
- [Utilização nas APIs](docs/UTILIZACAO_NAS_APIS.md)

## Autor

**FCG Tech**