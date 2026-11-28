# Inventory admin: .NET 10 Web API + React dashboard

[![CI](https://github.com/VivekSharma411/dotnet-api-react-dashboard/actions/workflows/ci.yml/badge.svg)](https://github.com/VivekSharma411/dotnet-api-react-dashboard/actions/workflows/ci.yml)

A small but complete admin product: a **.NET 10 minimal API** with **JWT authentication, role-based access, EF Core and PostgreSQL**, and a **React + TypeScript** dashboard to manage products and watch stock.

**Highlights**

- JWT sign-in with two roles: **admin** (full access) and **viewer** (read-only)
- Products CRUD with server-side validation, unique SKUs, search and pagination
- Dashboard summary: total units, inventory value, low/out-of-stock counts, stock by category
- Errors as standard **ProblemDetails**; the dashboard shows field errors next to each input
- Runs against **PostgreSQL**, or fully **in-memory** for a zero-setup demo
- Integration tests that call the real HTTP API; CI builds the API, runs tests, builds the Docker image, and lints/tests/builds the web app

## Run it

**Quick demo (no database):**

```bash
# API on http://localhost:5080
cd api/src/Inventory.Api
Database__Provider=InMemory dotnet run

# Dashboard on http://localhost:5173
cd web
npm install
npm run dev
```

**With PostgreSQL (Docker):**

```bash
docker compose up --build     # Postgres + API on http://localhost:5080
cd web && npm install && npm run dev
```

Sign in with a demo account:

| Role | Email | Password |
|---|---|---|
| Admin | admin@example.com | Admin123! |
| Viewer | viewer@example.com | Viewer123! |

## API

| Method | Path | Access |
|---|---|---|
| POST | `/api/auth/login` | Anyone |
| GET | `/api/products?search=&page=&pageSize=` | Signed in |
| GET | `/api/products/{id}` | Signed in |
| POST | `/api/products` | Admin |
| PUT | `/api/products/{id}` | Admin |
| DELETE | `/api/products/{id}` | Admin |
| GET | `/api/dashboard/summary` | Signed in |

The OpenAPI document is served at `/openapi/v1.json` in Development.

## Architecture

```mermaid
flowchart LR
  Web[React dashboard<br/>Vite + TypeScript] -- "JWT bearer" --> API
  subgraph API [.NET 10 minimal API]
    Auth[AuthEndpoints<br/>PasswordHasher + JWT] --> Db
    Products[ProductEndpoints<br/>validation, roles] --> Db
    Dash[DashboardEndpoints<br/>aggregates] --> Db
    Db[AppDbContext<br/>EF Core]
  end
  Db --> PG[(PostgreSQL)]
  Db -.-> Mem[(In-memory<br/>demo & tests)]
```

```
api/
  src/Inventory.Api/
    Program.cs           DI, auth, CORS, ProblemDetails, endpoint mapping
    Auth/                JWT options + token service
    Data/                AppDbContext (indexes, precision) + seed data
    Domain/              Product, User, roles
    Endpoints/           Auth, Products, Dashboard (minimal API groups)
  tests/Inventory.Api.Tests/   WebApplicationFactory integration tests
  Dockerfile
web/
  src/lib/api.ts         typed API client, ProblemDetails -> ApiError
  src/components/        LoginPage, Dashboard, ProductForm
docker-compose.yml       Postgres + API
```

### Key decisions

| Decision | Why |
|---|---|
| Minimal APIs grouped by feature | Less ceremony than controllers for a small API; each file reads top to bottom |
| Roles in the JWT, checked with `RequireRole` | Authorization lives on the endpoint, not scattered through handlers |
| Same 401 for unknown email and wrong password | Doesn't reveal which emails have accounts |
| `ProblemDetails` / `ValidationProblem` everywhere | One error shape the client can parse; field errors map straight onto the form |
| SKUs normalized (trimmed, upper-case) and uniquely indexed | Prevents duplicates like `acc-1` vs `ACC-1` at both API and database level |
| Configurable provider: PostgreSQL or in-memory | Same code for production and for tests/demos with no database server |
| `TimeProvider` injected | Timestamps and token expiry are testable |
| Integration tests through HTTP | Tests cover routing, auth, validation and EF Core together, not just isolated functions |
| Client ignores stale responses | Fast typing in search never shows results for an older query |

`EnsureCreated` and seed data keep the demo zero-setup. A production deployment would switch to EF Core migrations and set `Jwt__Key` from a secret store.

## Tests

```bash
dotnet test api/tests/Inventory.Api.Tests      # API integration tests
cd web && npm test                              # client unit tests
```

## License

MIT
