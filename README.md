# OrderFlow

Full-stack order and inventory app: an ASP.NET Core 8 REST API (EF Core, SQL Server) with an Angular 17 frontend. Customers register, browse products and place orders; stock is decremented atomically so concurrent orders cannot oversell. Admins manage the catalogue.

**Frontend:** Angular 17 SPA in `web/` (standalone components, signals, reactive forms, lazy routes, JWT interceptor, route guards). Pages: catalogue, cart, login/register, my orders (detail and cancel), admin product form.

**Stack:** C#, ASP.NET Core 8 (controllers), EF Core 8 + migrations, SQL Server 2022, JWT bearer auth with roles, xUnit + `WebApplicationFactory` (SQLite in-memory), Angular 17 + TypeScript, nginx, Docker / Docker Compose.

## Order placement flow

```mermaid
flowchart TD
  A[Customer submits order] --> B{Valid body?}
  B -- No --> B1[400 Bad request]
  B -- Yes --> C[Merge duplicate product lines]
  C --> D{All products exist?}
  D -- No --> D1[404 Not found]
  D -- Yes --> E[Begin transaction]
  E --> F[Take stock for next line only if stock is enough]
  F --> G{Stock taken?}
  G -- No --> G1[Rollback, 409 Conflict]
  G -- Yes --> H{More lines?}
  H -- Yes --> F
  H -- No --> I[Save order with price snapshot]
  I --> J[Commit, 201 Confirmed order]
```

Stock is taken with one conditional `UPDATE ... WHERE Stock >= qty`, not read-then-write. Zero rows updated means not enough stock.

## Data model

```mermaid
erDiagram
  USER ||--o{ ORDER : places
  ORDER ||--|{ ORDER_ITEM : contains
  PRODUCT ||--o{ ORDER_ITEM : "is sold as"
  USER { guid Id string Email string PasswordHash string Role }
  PRODUCT { guid Id string Sku string Name decimal Price int Stock }
  ORDER { guid Id guid UserId string Status decimal Total datetime CreatedAtUtc }
  ORDER_ITEM { guid Id guid OrderId guid ProductId int Quantity decimal UnitPrice }
```

## Endpoints

| Method | Path                            | Auth           | Result                                                      |
| ------ | ------------------------------- | -------------- | ----------------------------------------------------------- |
| POST   | `/api/auth/register`            | none           | 201 token, 409 if email exists                              |
| POST   | `/api/auth/login`               | none           | 200 token, 401 bad credentials                              |
| GET    | `/api/products?page=&pageSize=` | none           | paged product list                                          |
| GET    | `/api/products/{id}`            | none           | 200 / 404                                                   |
| POST   | `/api/products`                 | Admin          | 201, 409 if SKU exists, 403 non-admin                       |
| POST   | `/api/orders`                   | User           | 201, 400 invalid, 404 unknown product, 409 not enough stock |
| GET    | `/api/orders`                   | User           | my orders                                                   |
| GET    | `/api/orders/{id}`              | owner or Admin | 200 / 404                                                   |
| POST   | `/api/orders/{id}/cancel`       | owner or Admin | 200 and stock restored, 409 if already cancelled            |
| GET    | `/health`                       | none           | 200                                                         |

Errors are RFC 7807 `ProblemDetails` JSON with a `traceId` extension.

## Run

```bash
cp .env.example .env     # then edit the values
docker compose up --build
```

Web on `http://localhost:4200` (nginx serves the SPA and proxies `/api` to the API). API directly on `http://localhost:8080`. The `api` container starts after SQL Server is healthy and applies migrations on startup. Set `Admin__Email` / `Admin__Password` in `.env` to seed an admin user.

## Test

Backend tests use SQLite in-memory, so no SQL Server is needed.

```bash
dotnet test
# or without a local SDK:
docker run --rm -v "$PWD":/work -w /work mcr.microsoft.com/dotnet/sdk:8.0 dotnet test
```

Frontend dev server and unit tests: see [`web/README.md`](web/README.md).

## Design decisions

- **Atomic conditional UPDATE** for stock instead of read-modify-write: two concurrent orders cannot both pass a stale stock check.
- **One transaction per order**: if any line lacks stock, earlier lines are rolled back.
- **Price snapshot on `OrderItem.UnitPrice`**: later price changes do not rewrite past orders.
- **Uniform errors**: one exception middleware maps domain exceptions to `ProblemDetails`; stack traces go to the log, never to the client.
- **Secrets from environment**: JWT key, DB password and admin seed come from env vars (`.env` is git-ignored).
- **Foreign keys use `Restrict`** for users and products, so referenced rows cannot be deleted from under existing orders.

## Status

Verified on 2026-12-07:

- Backend: `dotnet test` ran 24 integration tests, all passed.
- `docker compose up` (SQL Server 2022, API, web) starts; EF migration applies on SQL Server; `/health` returns 200.
- Real stack, via API: ordering 3 of 5 units succeeds, a second order for 3 returns 409, stock stays at 2.
- Real stack, in a browser on port 4200: catalogue, add to cart, login as admin, place order, redirect to the order page.
- Frontend: 13 unit specs (Karma/Jasmine).

Not measured: load/throughput, test coverage. CI is not set up.
