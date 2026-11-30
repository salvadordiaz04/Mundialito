# Mundialito Web (Angular)

Angular 22 frontend for the Mundialito API: standalone components, signals, lazy-loaded routes and a typed API client.

## Structure

```
src/app/
  core/        api.service.ts (typed API client), models.ts, api-error.ts (problem details),
               list-state.ts (reusable paging/sorting/filter state), correlation.interceptor.ts
  shared/      pager (pagination), error-alert (shows API errors with code and trace id)
  features/    standings, scorers, teams, team-detail, matches, match-detail
```

- Components never build URLs or headers; they call `ApiService`.
- Every POST sends an `Idempotency-Key`. The key is created once per form submission and kept if the request fails, so retrying never creates duplicates.
- Every request sends an `X-Correlation-Id`, so a click in the UI can be found in the API logs.

## Run locally

```bash
npm install
npm start      # http://localhost:4200, proxies /api to http://localhost:5080
```

In Docker, nginx serves the app and proxies `/api` to the API container.
