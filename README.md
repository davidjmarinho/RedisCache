# RedisCache

## Visão Geral

A biblioteca RedisCache é uma solução de cache em memória que utiliza o Redis para otimizar as consultas ao banco de dados nas APIs de Pagamento, Notificações e Catálogo. O uso de cache pode melhorar significativamente o desempenho da aplicação, reduzindo a latência e a carga no banco de dados.

## Estrutura do Projeto

A biblioteca é organizada da seguinte forma:

- **Extensions**: Contém métodos de extensão para registrar a biblioteca no contêiner de injeção de dependência do .NET.
- **Interfaces**: Define a interface `ICacheService`, que especifica os métodos para interagir com o cache.
- **Services**: Implementa a lógica de interação com o Redis através da classe `RedisCacheService`.
- **Configuration**: Contém a classe `RedisCacheOptions`, que define as opções de configuração para a conexão com o Redis.

## Requisitos

- .NET 6.0 ou superior
- Redis instalado e em execução
- Pacote NuGet `StackExchange.Redis` para interagir com o Redis

## Instalação

Para adicionar a biblioteca ao seu projeto, siga os passos abaixo:

1. Clone o repositório ou baixe os arquivos da biblioteca.
2. Adicione a referência ao projeto `RedisCache.Library` no seu projeto existente.
3. Instale o pacote NuGet `StackExchange.Redis` se ainda não estiver instalado.

## Configuração

Para configurar a biblioteca, você precisará definir as opções de conexão com o Redis. Isso pode ser feito no arquivo de configuração da sua aplicação, onde você especificará a string de conexão e outras opções relevantes.

## Documentação Adicional

Para mais informações sobre como criar e implementar a biblioteca, consulte o arquivo [CRIACAO_E_IMPLEMENTACAO.md](docs/CRIACAO_E_IMPLEMENTACAO.md).

Para aprender como utilizar a biblioteca nas suas APIs, consulte o arquivo [UTILIZACAO_NAS_APIS.md](docs/UTILIZACAO_NAS_APIS.md).

## Contribuição

Contribuições são bem-vindas! Sinta-se à vontade para abrir issues ou pull requests para melhorias e correções.