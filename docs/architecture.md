# Architecture

## Layers and request flow

```mermaid
flowchart LR
    subgraph Browser
        UI[Angular 22 SPA<br/>ApiService + ListState<br/>X-Correlation-Id / Idempotency-Key]
    end

    subgraph Docker["docker compose"]
        NGINX[web: nginx<br/>static files + /api proxy]

        subgraph API["api: ASP.NET Core (.NET 10)"]
            MW[Middleware<br/>CorrelationId + TraceId<br/>Request logging / duration<br/>Idempotency]
            EP[Minimal API endpoints<br/>Result → 200/201/204/400/404/409]

            subgraph APP["Application"]
                CMD[Command handlers]
                QRY[Query contracts]
                EVH[Domain event handlers<br/>structured logs]
            end

            subgraph DOM["Domain (no dependencies)"]
                ENT[Team · Player · Match · Goal<br/>Result / Error<br/>StandingsCalculator]
                EVT[Domain events<br/>TeamCreated<br/>MatchResultRegistered]
            end

            subgraph INF["Infrastructure"]
                REPO[EF Core repositories]
                UOW[Unit of Work<br/>transaction + commit<br/>persist & publish events]
                DAP[Dapper query handlers<br/>stored procedures usp_*<br/>paging OFFSET/FETCH]
                IDS[Idempotency store]
                SEED[Seed on startup]
            end
        end

        DB[(db: SQL Server 2022<br/>Teams · Players · Matches · Goals<br/>DomainEvents · IdempotencyRecords)]
    end

    UI -->|/api| NGINX --> MW --> EP
    EP -->|commands| CMD --> REPO
    CMD --> UOW
    CMD --> ENT
    ENT --> EVT
    EP -->|queries| DAP
    MW --> IDS
    UOW -->|write side: EF Core| DB
    UOW -->|after commit| EVH
    DAP -->|read side: Dapper| DB
    IDS --> DB
    SEED --> UOW
```

## Write side (command)

```mermaid
sequenceDiagram
    participant C as Client
    participant M as IdempotencyMiddleware
    participant H as Command handler
    participant D as Domain aggregate
    participant U as UnitOfWork
    participant DB as SQL Server
    participant E as Event handlers / logs

    C->>M: POST /api/matches/{id}/result + Idempotency-Key
    M->>DB: key already stored?
    alt same key + same payload
        M-->>C: original response (Idempotent-Replayed: true)
    else same key + different payload
        M-->>C: 409 Conflict
    else new key
        M->>H: execute
        H->>D: RegisterResult(...) → Result
        D-->>H: success + MatchResultRegistered event
        H->>U: CommitAsync()
        U->>DB: BEGIN TRAN · SaveChanges · insert DomainEvents · COMMIT
        U->>E: publish events (after commit)
        H-->>M: Result → 200 OK
        M->>DB: store response for the key
        M-->>C: 200 OK
    end
```

## Read side (query)

`GET` endpoints call `IQueryHandler<TQuery, TResult>` implementations in Infrastructure that use **only Dapper calling stored procedures** (`usp_*`).
Filters, sorting (whitelisted keys, `CASE` in `ORDER BY`) and paging (`OFFSET … FETCH`) run inside the procedures; each paged procedure returns the total count as a first result set.
The standings procedure aggregates one row per team, and the domain `StandingsCalculator` applies points and ordering.
The `.sql` files are embedded resources deployed on startup with `CREATE OR ALTER PROCEDURE`.

## Traceability

| Where | What |
|---|---|
| Every request | `X-Correlation-Id` (from client or generated) and `X-Trace-Id` response headers; both added to every log entry |
| Request log | method, path, status code, duration in ms; level by status (Info / Warning / Error) |
| Domain events | stored in `DomainEvents` with their `TraceId` in the same transaction, then logged by handlers |
| Errors | problem details include `errorCode`, `traceId` and `correlationId` |
