# Mundialito – Corporate Football Tournament

A tournament management system: **.NET 10** API (Clean Architecture + CQRS) and an **Angular 22** frontend.

> The original brief asked for a Next.js frontend. I chose **Angular** on purpose: it is the frontend framework I use in production, and the API is fully decoupled, so any client can consume it.

## Quick start (Docker)

```bash
cp .env.example .env        # set MSSQL_SA_PASSWORD
docker compose up --build
```

- Web: http://localhost:3000
- API + Swagger: http://localhost:8080/swagger
- SQL Server: localhost,1433 (user `sa`)

## Screenshots

| Standings | Matches |
|---|---|
| ![Standings](docs/screenshots/standings.png) | ![Matches](docs/screenshots/matches.png) |

**Match detail with scorers**

![Match detail](docs/screenshots/match-detail.png)

## Docs and tools

- **Architecture diagram**: [docs/architecture.md](docs/architecture.md) (layers, CQRS, Unit of Work, idempotency, events, logs, trace flow, Docker)
- **Postman**: import `postman/Mundialito.postman_collection.json` and one of the environments (`docker` → :8080, `local` → :5080), then run the collection in order. It covers CRUD, filters, paging, idempotency (replay, conflict, missing key, idempotent DELETE) and error cases.
- **Swagger**: `/swagger`. POST endpoints show the required `Idempotency-Key` header.

## Architecture at a glance

| Layer | Project | Depends on | Responsibility |
|---|---|---|---|
| Domain | `Mundialito.Domain` | nothing | Entities, business rules, `Result`/`Error`, domain events, standings rules |
| Application | `Mundialito.Application` | Domain | Commands + handlers, query contracts + DTOs, `IUnitOfWork`, repositories (contracts), idempotency logic |
| Infrastructure | `Mundialito.Infrastructure` | Application | EF Core (write side), Dapper query handlers (read side), Unit of Work, idempotency store, seed |
| Api | `Mundialito.Api` | Infrastructure | Minimal API endpoints, middleware (correlation id, request logging, idempotency), error mapping |

### Key decisions

- **CQRS**: commands use EF Core repositories and always finish with `IUnitOfWork.CommitAsync()`. Queries are implemented **only with Dapper calling stored procedures** (`Persistence/StoredProcedures/*.sql`). The procedures page in SQL (`OFFSET … FETCH`), so nothing is loaded into memory to be paged, and sort with whitelisted keys (`CASE` in `ORDER BY`, no dynamic SQL). They are embedded in the Infrastructure assembly and deployed on startup with `CREATE OR ALTER`.
- **Unit of Work**: the only place that calls `SaveChanges`. It opens a transaction, stores the domain events raised by the aggregates in the `DomainEvents` table (same transaction), commits, and only then publishes the events.
- **Result pattern**: business failures are values (`Result`, `Result<T>`, `Error` with code, message and type). The API maps them to `400 / 404 / 409`; exceptions are reserved for truly unexpected failures (`500`).
- **Idempotent POST**: every POST requires an `Idempotency-Key` header. The first successful response is stored; repeating the same request returns the same response (header `Idempotent-Replayed: true`) without creating duplicates; reusing the key with a different body returns `409`.
- **Idempotent DELETE**: deleting something that no longer exists still returns `204`.
- **Standings**: SQL aggregates one row per team (played, won, drawn, lost, goals). Points and ordering (points → goal difference → goals for) come from `StandingsCalculator` in the Domain, so the rules live in one place and are unit tested.
- **Observability**: Serilog structured logs, a `CorrelationId` per request (`X-Correlation-Id`), the `TraceId` returned in `X-Trace-Id`, request duration logging, and domain events logged and persisted with their `TraceId`.
- **No MediatR**: handlers are injected directly into the endpoints through small `ICommandHandler` / `IQueryHandler` interfaces.

## Run locally (without Docker for the API)

Requirements: .NET 10 SDK, Node.js 22, and SQL Server (for example `docker compose up -d db`).

1. Store your connection string as a user secret (it never goes into the repository):
   ```bash
   dotnet user-secrets set "ConnectionStrings:Mundialito" "Server=localhost,1433;Database=Mundialito;User Id=sa;Password=<your password>;TrustServerCertificate=True;Encrypt=False" --project src/Mundialito.Api
   ```
2. Run the API:
   ```bash
   dotnet run --project src/Mundialito.Api
   ```
3. Open Swagger at `http://localhost:5080/swagger`.
4. Run the frontend: `cd web && npm install && npm start`, then open http://localhost:4200 (it proxies `/api` to the API).

On first start the database is created and seeded automatically when empty: **4 teams, 5 players per team, 6 matches, 3 with results**, so the standings and top scorers can be tested right away.

## Run the tests

```bash
dotnet test
```

28 unit tests cover: standings ordering, points, goal difference, the Result pattern, idempotency (replay, conflict, retry after failure) and Unit of Work commit behavior (no commit → nothing saved, multi-repository commit, events stored/published once, rollback on failure). Unit of Work tests use in-memory SQLite, which supports real transactions.

## API overview

| Method | Route | Notes |
|---|---|---|
| GET | `/api/teams` | filters `name`, `city`; sort `name`, `city`, `createdAt`, `playerCount` |
| GET | `/api/teams/{id}` | |
| POST | `/api/teams` | requires `Idempotency-Key` → `201` + `Location` |
| PUT | `/api/teams/{id}` | full replacement → `204` |
| PATCH | `/api/teams/{id}` | partial update → `204` |
| DELETE | `/api/teams/{id}` | idempotent → `204`; `409` if the team has matches |
| GET | `/api/teams/{id}/players` | players of a team |
| POST | `/api/teams/{id}/players` | requires `Idempotency-Key` |
| GET | `/api/players` | filters `teamId`, `name`, `position` |
| GET / PUT / PATCH / DELETE | `/api/players/{id}` | |
| GET | `/api/matches` | filters `dateFrom`, `dateTo`, `teamId`, `status` |
| GET | `/api/matches/{id}` | includes goals |
| POST | `/api/matches` | schedule; requires `Idempotency-Key` |
| POST | `/api/matches/{id}/result` | register result + scorers; requires `Idempotency-Key`; `409` if already finished |
| PATCH | `/api/matches/{id}` | reschedule (date / venue) |
| DELETE | `/api/matches/{id}` | only scheduled matches |
| GET | `/api/standings` | tournament table |
| GET | `/api/top-scorers` | filter `teamId` |

Every list endpoint accepts `pageNumber`, `pageSize` (max 100), `sortBy` and `sortDirection` (`asc`/`desc`) and returns:

```json
{ "data": [], "pageNumber": 1, "pageSize": 10, "totalRecords": 50, "totalPages": 5 }
```

Errors use RFC 7807 problem details with `errorCode`, `traceId` and `correlationId`.
