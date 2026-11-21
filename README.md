# Lunch Delivery Management

API para gerenciar **assinaturas de almoço** (subscriptions) e as **entregas** (deliveries) registradas em cada uma.

## Stack

| Camada | Tecnologia |
|---|---|
| Runtime | .NET 10 (C#, nullable habilitado) |
| Web | ASP.NET Core Minimal APIs |
| Persistência | Entity Framework Core 10 + Npgsql (PostgreSQL) |
| Documentação | OpenAPI nativo do .NET + [Scalar](https://scalar.com) |
| Validação | Validação nativa do .NET 10 (`AddValidation` + DataAnnotations) |
| Erros | `ProblemDetails` (RFC 9457) |

## Regras de negócio

- Uma subscription tem **no máximo 20 deliveries**. Ao atingir o limite, a API retorna `409 Conflict`.
- O limite é garantido mesmo sob concorrência: o registro de uma delivery trava a linha da subscription (`SELECT ... FOR UPDATE`) antes de contar.
- A data de uma delivery é opcional. Quando não é informada, vale a data/hora atual em UTC.
- **Datas no futuro são rejeitadas** com `400 Bad Request`.
- Criar uma subscription **não** cria deliveries: elas são registradas por um endpoint próprio.
- Excluir uma subscription exclui também todas as suas deliveries.

## Organização do projeto

```
LunchDeliveryManagement.slnx
src/LunchDeliveryManagement.Api/
├── Program.cs                  # Pipeline HTTP, OpenAPI/Scalar, ProblemDetails, validação
├── Configuration/              # Registro de dependências (DbContext, repositórios, serviços)
├── Endpoints/                  # Definição das rotas (Minimal APIs)
├── Services/                   # Regras de negócio; orquestram os repositórios
│   └── Interface/
├── Data/
│   ├── AppDbContext.cs
│   ├── Configuration/          # Mapeamento EF Core (tabelas, colunas, relacionamentos)
│   └── Repositories/           # Acesso a dados
│       └── Interface/
├── Entities/                   # Entidades persistidas (Subscription, Delivery)
├── Dtos/                       # Contratos de entrada/saída da API e mapeamentos
├── Common/Pagination/          # PagedResult<T>
├── Migrations/                 # Migrations do EF Core
└── LunchDeliveryManagement.Api.http   # Requisições de exemplo
tests/LunchDeliveryManagement.Api.UnitTests/
└── Services/                   # Testes unitários do SubscriptionService (um arquivo por método)
```

### Responsabilidade de cada camada

O fluxo é sempre **Endpoints → Services → Repositories**.

- **Endpoints** recebem a requisição, chamam o serviço e traduzem o resultado em resposta HTTP. Nunca acessam repositórios.
- **Services** concentram as regras de negócio (limite de deliveries, data padrão, rejeição de datas futuras) e devolvem DTOs, nunca entidades.
- **Repositories** fazem apenas persistência (consultar, inserir, remover, contar, travar, abrir transação). **Não contêm regras de negócio.**

## Como executar

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- PostgreSQL acessível (local ou em container)
- Ferramenta do EF Core, para aplicar as migrations:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

### 1. Subir o PostgreSQL (opcional, via Docker)

```bash
docker run -d --name lunch-delivery-db \
  -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=<sua-senha> -e POSTGRES_DB=dev \
  -p 5432:5432 postgres:17
```

### 2. Configurar a connection string

A connection string **não é versionada**. Em desenvolvimento ela fica no User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=dev;Username=postgres;Password=<sua-senha>" \
  --project src/LunchDeliveryManagement.Api
```

Fora de Development, use a variável de ambiente `ConnectionStrings__DefaultConnection`.
Se nenhuma das duas estiver configurada, a aplicação não sobe e informa como configurar.

Detalhes sobre como consultar, editar e remover o segredo estão em [Gerenciando o User Secrets](#gerenciando-o-user-secrets).

### 3. Aplicar as migrations

```bash
dotnet ef database update --project src/LunchDeliveryManagement.Api
```

As tabelas são criadas no schema `food_delivery_schema`.

### 4. Executar a API

```bash
dotnet run --project src/LunchDeliveryManagement.Api --launch-profile http
```

| Recurso | URL |
|---|---|
| API | http://localhost:5221 |
| Documentação interativa (Scalar) | http://localhost:5221/scalar |
| Documento OpenAPI | http://localhost:5221/openapi/v1.json |

> O Scalar e o documento OpenAPI só ficam disponíveis no ambiente **Development**.
> O perfil `https` também expõe a API em https://localhost:7101.

## Gerenciando o User Secrets

O User Secrets guarda configurações sensíveis **fora da pasta do projeto**, num arquivo por usuário que nunca entra no Git:

```
~/.microsoft/usersecrets/40e555fe-4279-423d-955c-7ba8a2f7afbe/secrets.json
```

O identificador `40e555fe-...` vem do `UserSecretsId` do `.csproj`, que é versionado. O conteúdo do `secrets.json` não é.

### Primeira configuração (depois de clonar o projeto)

Não é preciso rodar `dotnet user-secrets init`: o projeto já está configurado. Basta criar o valor, com os dados do PostgreSQL da sua máquina:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=dev;Username=postgres;Password=<sua-senha>" \
  --project src/LunchDeliveryManagement.Api
```

O comando cria o `secrets.json` se ele ainda não existir.

### Comandos úteis

```bash
# Ver o que está configurado
dotnet user-secrets list --project src/LunchDeliveryManagement.Api

# Criar ou alterar um valor
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<valor>" --project src/LunchDeliveryManagement.Api

# Remover um valor
dotnet user-secrets remove "ConnectionStrings:DefaultConnection" --project src/LunchDeliveryManagement.Api

# Apagar todos os segredos do projeto
dotnet user-secrets clear --project src/LunchDeliveryManagement.Api
```

- **Formato da chave:** os níveis do JSON são separados por `:`. `ConnectionStrings:DefaultConnection` equivale a `{ "ConnectionStrings": { "DefaultConnection": "..." } }`.
- **Aspas:** coloque o valor entre aspas, porque a connection string tem `;`.
- **`--project`:** pode ser omitido se o comando for executado dentro de `src/LunchDeliveryManagement.Api`.

### Editando o arquivo diretamente

O `secrets.json` também pode ser editado à mão, no mesmo formato do `appsettings.json`. No Visual Studio, clique com o botão direito no projeto e escolha **Manage User Secrets** para abrir o arquivo.

### Observações

- **Reinicie a aplicação depois de alterar um segredo.** A connection string é lida uma única vez, na inicialização.
- **O User Secrets só é lido no ambiente Development.** Os perfis do `launchSettings.json` já usam esse ambiente. Nos demais, use a variável de ambiente `ConnectionStrings__DefaultConnection`.
- **É um recurso só para desenvolvimento.** O arquivo não é criptografado, apenas fica fora do repositório. Em produção, use variáveis de ambiente ou um cofre de segredos, como Azure Key Vault ou AWS Secrets Manager.

## Endpoints

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| `POST` | `/subscriptions` | Cria uma subscription | 201, 400 |
| `GET` | `/subscriptions?pageNumber=1&pageSize=20&name=` | Lista paginada, com filtro opcional por nome (sem diferenciar maiúsculas/minúsculas) | 200 |
| `GET` | `/subscriptions/{id}` | Detalhes da subscription, com deliveries e `deliveryCount` | 200, 404 |
| `DELETE` | `/subscriptions/{id}` | Exclui a subscription e suas deliveries | 204, 404 |
| `POST` | `/subscriptions/{id}/deliveries` | Registra uma delivery (corpo opcional: `{ "createdAt": "2026-11-12T12:30:00-03:00" }`) | 204, 400, 404, 409 |

Detalhes:

- **Paginação:** `pageNumber` começa em 1; `pageSize` tem padrão 20 e máximo 100.
- **Datas:** envie no formato ISO 8601 **com fuso** (`-03:00` ou `Z`). As datas são armazenadas em UTC.
- **Exemplos:** o arquivo [`LunchDeliveryManagement.Api.http`](src/LunchDeliveryManagement.Api/LunchDeliveryManagement.Api.http) tem requisições prontas para o VS Code (extensão REST Client) ou para o Visual Studio/Rider.

## Testes

Os testes unitários ficam em `tests/LunchDeliveryManagement.Api.UnitTests` e usam **xUnit** + **NSubstitute**.
Eles cobrem as regras do `SubscriptionService` com o repositório simulado (mock), então **não precisam de banco de dados**.

```bash
dotnet test
```

## Migrations

```bash
# Criar uma nova migration
dotnet ef migrations add <NomeDaMigration> --project src/LunchDeliveryManagement.Api

# Aplicar no banco configurado
dotnet ef database update --project src/LunchDeliveryManagement.Api
```

Se o `dotnet ef` reclamar de connection string ausente, acrescente `-- --environment Development` ao comando para que ele leia o User Secrets.
