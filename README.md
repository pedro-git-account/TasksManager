# TasksManager - Gerenciador de tarefas com API REST e bot do Discord

---
⚠️ **Projeto de estudo não mantido ativamente:** esse projeto não é mantido e não será atualizado.

---
## Funcionalidades
- **Login:** Discord OAuth2;
- **CRUD:** Métodos e rotas para criar, ler, atualizar e excluir tarefas;
- **Paginação:** Com cursor e UUID v7;
- **Concorrência:** Otimista, usando `xmin` do PostgreSQL;
- **API REST:** Com rate limiting e todas as funcionalidades do sistema;
- **Bot do Discord**: Interface diferente para interagir com o sistema através dos comandos `/criar_tarefa` e `/painel_tarefas`:

![Painel de tarefas no Discord](docs/painel_tarefas.png)

---
## Stack
- **Linguagem/runtime:** C# 15 / .NET 11;
- **ORM:** Entity Framework Core;
- **Banco de dados:** PostgreSQL 18;
- **Frameworks:** ASP.NET Core e NetCord.Hosting;
- **Logging:** Serilog;
- **Documentação interativa:** Scalar;
- **Testes:** xUnit e Testcontainers;
- **Containerização:** Docker/Compose.

---
## Arquitetura
```
-> Tasks.Domain (Domínio com as regras de negócio)
    -> Tasks.Application (Contratos, interfaces e alguns DTOs)
        -> Tasks.Infrastructure (Cuida do database e implementa ITaskService)
        -> Tasks.Api & Tasks.NetCord (Adaptadores em cima disso)
            -> Tasks.Host (Inicialização, configurações e DI)
```

---
## Como Rodar

### 1. Configuração
Copie o `.env.example` para um `.env` e preencha as variáveis:
- **Obrigatórias:** `Discord__ClientId`, `Discord__ClientSecret` e as credenciais `POSTGRES_*`;
- **Opcional com ressalva (bot):** `Discord__Token` (precisa se for rodar com o bot do Discord, **e por padrão o Dockerfile roda com argumento `netcord`**, substitua por `ENTRYPOINT ["dotnet", "Tasks.Host.dll"]` caso não queira o bot junto);
- **Opcional (CORS):** `Frontend__Url` (se preenchida, libera CORS para essa origem, **deixe vazio (`""`) se não possuir frontend**).

No Discord Developer Portal, adicione a Redirect URI de acordo com como for rodar:
- Docker: `http://localhost:8080/signin-discord`
- Localmente: `http://localhost:5223/signin-discord`

### 2. Rodando com Docker (API + Bot + Banco)
```bash
docker compose up --build
```
- Sobe o PostgreSQL 18, aplica as migrations automaticamente e inicia a API junto com o bot;
- Disponível em `http://localhost:8080` (documentação Scalar em `/scalar`).

### 3. Rodando localmente (.NET 11 + PostgreSQL)
Com um PostgreSQL rodando, adicione `ConnectionStrings__Default` no `.env` (exemplo: `Host=localhost;Port=5432;Database=...;Username=...;Password=...`):
- **Apenas a API:** `dotnet run --project src/Tasks.Host`
- **API + Bot:** `dotnet run --project src/Tasks.Host -- netcord`
- Disponível em `http://localhost:5223` (Scalar em `/scalar`).

### 4. Testes
```bash
dotnet test
```
*(Precisa do Docker rodando por causa do Testcontainers nos testes da API.)*

### 5. Extra
Em `/src/Tasks.Host/appsettings.json`, o tamanho das páginas pode ser alterado editando `"PageSize": 25`, 25 é o tamanho padrão pois os menus de seleção do Discord atualmente suportam 25 opções, modificar isso pode ocasionar comportamentos inesperados no bot.

---
## Endpoints

### Autenticação
- `GET /auth/login`, para fazer login via Discord OAuth2;
- `GET /auth/me`, retorna o seu id do Discord e nome de usuário;
- `POST /auth/logout`, para fazer logout.

### Tarefas
- `POST /tasks`, cria uma tarefa associada ao usuário;
- `POST /tasks/{id}/complete`, completa uma tarefa pelo id;
- `GET /tasks/count`, retorna a quantidade total de tarefas do usuário;
- `GET /tasks/{id}`, busca uma tarefa pelo id;
- `PATCH /tasks/{id}`, permite atualizar a descrição de uma tarefa;
- `DELETE /tasks/{id}`, exclui a tarefa do usuário pelo id;
- `GET /tasks/after`, recebe um `cursor` e retorna um `PageResult` respectivo à página em forma de JSON, se o `cursor` não for enviado, retorna a primeira página;
- `GET /tasks/before`, comportamento semelhante ao anterior, mas sem o `cursor` retorna a última página.

---
## Decisões técnicas / o que eu aprendi
- **Arquitetura em camadas:** como organizar um sistema adaptável e com baixo acoplamento estabelecendo contratos, permitindo usar o mesmo `ITaskService` em uma API REST padronizada e um bot do Discord sem necessidade dos consumidores saberem detalhes internos do banco de dados, seguindo alguns princípios SOLID, abstração e encapsulamento;
- **Result pattern:** usar union type com `[Union]/IUnion` e closed hierarchies para modelar o domínio de forma organizada, com um `Result<T, TError>` escrito à mão para evitar valores nulos e métodos para lidar melhor com o wrapper, assim usando valores ao invés de exceções para erros esperados e hierarquia de erros com `Error` (`InvalidData`, `NotFound`, `Conflict`), isso torna os retornos dos métodos mais honestos e força o consumidor a tratar os erros;
- **Segurança:** autenticação (OAuth2), autorização (`[Authorize]`), rate limiting e queries filtrando pelo id do dono, fazendo com que usuários que não sejam o dono não tenham acesso à tarefa mesmo com o id da tarefa estando certo, retornando `404 Not Found` ao invés de `403 Forbidden`, que vazaria a existência da entidade para outros usuários além do dono.
- **Concorrência:** usar a coluna `xmin` do PostgreSQL como versão para concorrência otimista e evitar conflitos com a abordagem "db wins";
- **EF Core:** queries com `AsNoTracking()` e uso de `ExecuteUpdateAsync/ExecuteDeleteAsync` ao invés de tracking e carregar entidades sempre;
- **Compatibilidade do contrato:** tipo `ulong` sendo convertido para `string` no JSON (`UlongAsStringConverter`), permitindo que clientes JS/TS e outros não tenham problemas com números extensos e arredondamentos;
- **Operação robusta:** uso de um `GlobalExceptionHandler` devolvendo `ProblemDetails`, `DbHealth` bloqueando boot se houver mudança de model sem migration, `Dockerfile` + `compose.yaml` (com `.env` e `/tests` devidamente fora do build no `.dockerignore` e `.env` no .gitignore), testes unitários para o domínio e testes de integração para a API com Testcontainers e banco de dados real.

---
Licença Unlicense.