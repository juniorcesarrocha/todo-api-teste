# TodoApi

API REST de tarefas (TODO) em .NET 10, feita com minimal APIs, EF Core 10 e SQLite, organizada em Clean Architecture.

## Como executar

```powershell
dotnet run --project src/TodoApi.Api
```

O perfil `http` sobe a API em `http://localhost:5164`. O perfil `https` usa `https://localhost:7272` e mantém o endereço http. No ambiente `Development` a API:

- aplica as migrations ao iniciar (o banco `todo.db` é criado no diretório de trabalho);
- publica o documento OpenAPI em `/openapi/v1.json`;
- abre a interface do Scalar em `/scalar`.

O arquivo [`src/TodoApi.Api/TodoApi.Api.http`](src/TodoApi.Api/TodoApi.Api.http) traz exemplos prontos de todas as requisições.

## Visão geral dos endpoints

| Método | Rota | Descrição | Sucesso |
|---|---|---|---|
| `GET` | `/health` | Health check | `200` |
| `GET` | `/api/v1/todos` | Lista tarefas com filtros e paginação | `200` |
| `GET` | `/api/v1/todos/{id}` | Obtém uma tarefa pelo id | `200` |
| `GET` | `/api/v1/todos/completed/count` | Conta as tarefas concluídas | `200` |
| `GET` | `/api/v1/todos/pending/oldest` | Obtém a tarefa pendente mais antiga | `200` |
| `GET` | `/api/v1/todos/overdue` | Lista as tarefas vencidas e não concluídas | `200` |
| `POST` | `/api/v1/todos` | Cria uma tarefa | `201` |
| `PUT` | `/api/v1/todos/{id}` | Atualiza os dados de uma tarefa | `200` |
| `PATCH` | `/api/v1/todos/{id}/priority` | Altera somente a prioridade de uma tarefa | `200` |
| `PATCH` | `/api/v1/todos/{id}/complete` | Marca uma tarefa como concluída | `204` |
| `PATCH` | `/api/v1/todos/{id}/reopen` | Reabre uma tarefa concluída | `204` |
| `DELETE` | `/api/v1/todos/{id}` | Remove uma tarefa | `204` |

O `{id}` é um GUID. Um valor que não é GUID não casa com a rota e a resposta é `404`.

## Modelo de dados

### Tarefa (`TodoResponse`)

```json
{
  "id": "019391a2-7c1e-7d3a-9b1f-2f6c8e4a1b23",
  "title": "Escrever relatório",
  "description": "Relatório mensal de vendas",
  "isCompleted": false,
  "priority": "High",
  "dueDate": "2026-12-01",
  "createdAt": "2026-11-20T14:03:12.511+00:00",
  "updatedAt": "2026-11-20T14:03:12.511+00:00",
  "completedAt": null,
  "tags": ["casa", "urgente"]
}
```

| Campo | Tipo | Observações |
|---|---|---|
| `id` | GUID | Versão 7 (ordenável pelo momento da criação) |
| `title` | string | Obrigatório, até 200 caracteres, sem espaços nas pontas |
| `description` | string \| null | Até 1000 caracteres. Texto em branco é gravado como `null` |
| `isCompleted` | boolean | |
| `priority` | string | `Low`, `Medium` ou `High` (enums são serializados como texto) |
| `dueDate` | data \| null | Formato `AAAA-MM-DD` |
| `createdAt` | data/hora | ISO 8601 com fuso, em UTC |
| `updatedAt` | data/hora | Muda a cada alteração |
| `completedAt` | data/hora \| null | Preenchido ao concluir, limpo ao reabrir |
| `tags` | string[] | Normalizadas e em ordem alfabética (veja [Regras das tags](#regras-das-tags)) |

### Regras das tags

- Cada tag passa por `trim`, vira minúscula e é normalizada em Unicode NFC. Repetições são descartadas.
- Uma tag aceita letras (de qualquer alfabeto), dígitos, `-` e `_`, com até 30 caracteres.
- Uma tarefa tem no máximo 10 tags.
- Uma tag vazia ou só com espaços é rejeitada com `400`.

## Endpoints

### `GET /health`

Responde `200` com o corpo `Healthy` quando a API está de pé. Não tem rate limiting.

### `GET /api/v1/todos`

Lista tarefas da mais recente para a mais antiga (por `createdAt` e depois `id`, ambos decrescentes).

Parâmetros de query (todos opcionais):

| Parâmetro | Tipo | Padrão | Descrição |
|---|---|---|---|
| `isCompleted` | boolean | — | Filtra por situação |
| `priority` | `Low` \| `Medium` \| `High` | — | Filtra por prioridade |
| `search` | string | — | Busca o texto no título ou na descrição. `%` e `_` são tratados como texto literal |
| `tags` | string (repetível) | — | Retorna só as tarefas que têm **todas** as tags informadas, ex.: `?tags=casa&tags=urgente`. Passam pela mesma normalização das tags gravadas; valores em branco são ignorados |
| `page` | int | `1` | Valores menores que 1 viram 1 |
| `pageSize` | int | `20` | Limitado ao intervalo de 1 a 100 |

Resposta `200`:

```json
{
  "items": [ { "id": "…", "title": "…" } ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 42,
  "totalPages": 3
}
```

`items` traz objetos `TodoResponse` completos.

### `GET /api/v1/todos/{id}`

| Status | Quando |
|---|---|
| `200` | Retorna o `TodoResponse` |
| `404` | Tarefa não encontrada |

### `GET /api/v1/todos/completed/count`

Resposta `200`:

```json
{ "count": 7 }
```

### `GET /api/v1/todos/pending/oldest`

Retorna a tarefa não concluída com o `createdAt` mais antigo.

| Status | Quando |
|---|---|
| `200` | Retorna o `TodoResponse` |
| `404` | Não há tarefas pendentes |

### `GET /api/v1/todos/overdue`

Retorna `200` com um array de `TodoResponse` (vazio se nada estiver vencido). Uma tarefa está vencida quando:

- não está concluída (`isCompleted` é `false`);
- tem `dueDate` e ela é **anterior** à data de hoje em UTC. Uma tarefa que vence hoje ainda não está vencida.

Tarefas sem `dueDate` nunca aparecem. A lista vem ordenada por `dueDate` ascendente, ou seja, da mais atrasada para a mais recente. No empate, vale a ordem de criação (`createdAt` e depois `id`, ascendentes). A resposta não é paginada.

### `POST /api/v1/todos`

Corpo:

```json
{
  "title": "Escrever relatório",
  "description": "Relatório mensal de vendas",
  "priority": "High",
  "dueDate": "2026-12-01",
  "tags": ["Casa", "urgente"]
}
```

| Campo | Obrigatório | Padrão |
|---|---|---|
| `title` | sim | — |
| `description` | não | `null` |
| `priority` | não | `Medium` |
| `dueDate` | não | `null` |
| `tags` | não | sem tags |

| Status | Quando |
|---|---|
| `201` | Tarefa criada. O corpo traz o `TodoResponse` e o header `Location` aponta para `/api/v1/todos/{id}` |
| `400` | Corpo inválido (veja [Erros](#erros)) |

### `PUT /api/v1/todos/{id}`

Substitui `title`, `description`, `priority` e `dueDate`. Campos omitidos nesse grupo voltam ao valor padrão (`description` e `dueDate` viram `null`, `priority` vira `Low`), então envie sempre o estado completo.

O campo `tags` é a exceção:

- **omitido ou `null`**: as tags atuais são mantidas;
- **lista** (inclusive `[]`): substitui as tags atuais.

```json
{
  "title": "Escrever relatório (revisado)",
  "description": null,
  "priority": "Medium",
  "dueDate": null,
  "tags": ["trabalho"]
}
```

| Status | Quando |
|---|---|
| `200` | Retorna o `TodoResponse` atualizado |
| `400` | Corpo inválido |
| `404` | Tarefa não encontrada |

### `PATCH /api/v1/todos/{id}/priority`

Altera somente a `priority`; nenhum outro campo muda. `updatedAt` passa a ser o horário da alteração, exceto quando a prioridade enviada é igual à atual (a operação é idempotente e não altera nada).

```json
{
  "priority": "High"
}
```

O campo `priority` é obrigatório e aceita `Low`, `Medium` ou `High`.

| Status | Quando |
|---|---|
| `200` | Retorna o `TodoResponse` atualizado |
| `400` | Corpo inválido: `priority` ausente ou `null` (resposta com `errors`), valor desconhecido ou JSON malformado |
| `404` | Tarefa não encontrada |

### `PATCH /api/v1/todos/{id}/complete`

Marca a tarefa como concluída e preenche `completedAt`. É idempotente: concluir uma tarefa já concluída não altera nada.

| Status | Quando |
|---|---|
| `204` | Sucesso |
| `404` | Tarefa não encontrada |

### `PATCH /api/v1/todos/{id}/reopen`

Reabre a tarefa e limpa `completedAt`. Também é idempotente.

| Status | Quando |
|---|---|
| `204` | Sucesso |
| `404` | Tarefa não encontrada |

### `DELETE /api/v1/todos/{id}`

| Status | Quando |
|---|---|
| `204` | Tarefa removida |
| `404` | Tarefa não encontrada |

## Erros

As respostas de erro seguem o formato ProblemDetails ([RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)), com `Content-Type: application/problem+json`.

| Status | Causa |
|---|---|
| `400` | Falha de validação dos DataAnnotations (título ausente ou longo demais, descrição longa demais). A resposta traz um objeto `errors` com as mensagens por campo |
| `400` | Regra de negócio violada (por exemplo, tag inválida ou mais de 10 tags). `title` é "Regra de negócio violada" e `detail` traz a mensagem |
| `400` | JSON malformado ou com valor de enum desconhecido |
| `404` | Recurso não encontrado |
| `429` | Limite de requisições excedido (veja abaixo) |
| `500` | Erro inesperado. O `detail` é omitido para não expor detalhes internos |

Exemplo de regra de negócio violada:

```json
{
  "title": "Regra de negócio violada",
  "status": 400,
  "detail": "A tarefa pode ter no máximo 10 tags."
}
```

## Rate limiting

Todas as rotas de `/api/v1/todos` usam uma janela fixa por IP do cliente. Ao estourar o limite a API responde `429` com o header `Retry-After` (em segundos). Os limites ficam na seção `RateLimiting` do `appsettings.json`:

| Opção | Padrão | Descrição |
|---|---|---|
| `PermitLimit` | `100` | Requisições permitidas por janela |
| `WindowSeconds` | `60` | Duração da janela, em segundos |
| `QueueLimit` | `0` | Requisições excedentes que esperam na fila (0 desliga a fila) |

Os contadores ficam em memória, então com várias instâncias cada uma aplica o limite separadamente.

## Testes

```powershell
dotnet test
```
