# NAZARIX .NET API (`api-dotnet`)

ASP.NET Core 10 Clean Architecture backend for **NAZARIX** (`Nazarix.Domain`, `Nazarix.Application`, `Nazarix.Infrastructure`, `Nazarix.Api`) backed by Entity Framework Core, ASP.NET Core Identity, JWT Bearer authentication, Serilog structured logging, and SQL Server.

## API Endpoints (`v1`)

| Group | Method & Path | Auth | Purpose |
|---|---|---|---|
| Health | `GET /api/v1/health` (and `/api/health`) | Public | Reports API and database connectivity status |
| Auth | `POST /api/v1/auth/register` | Public | Registers a Consumer account and issues JWT + refresh token |
| Auth | `POST /api/v1/auth/login` | Public | Authenticates user and issues JWT + refresh token |
| Auth | `POST /api/v1/auth/refresh` | Public | Rotates refresh token with reuse protection |
| Auth | `POST /api/v1/auth/logout` | Bearer | Revokes active refresh token |
| Auth | `GET /api/v1/auth/me` | Bearer | Returns authenticated user profile & roles |
| Evidence | `GET /api/v1/evidence` | Owner Policy | Lists owner-isolated saved evidence (`?limit=1..500`) |
| Evidence | `GET /api/v1/evidence/audit` | Reviewer / Admin | Cross-owner audit listing for Reviewer/Admin roles |
| Evidence | `GET /api/v1/evidence/{id}` | Owner Policy | Fetches single owner record (`403` cross-owner blocked) |
| Evidence | `POST /api/v1/evidence` | Owner Policy | Persists a dark-pattern finding to SQL Server |
| Evidence | `PATCH /api/v1/evidence/{id}/review` | Owner Policy | Updates triage status with SQL Server `rowversion` check (`409` on conflict) |
| Evidence | `DELETE /api/v1/evidence/{id}` | Owner Policy | Deletes a single owner record |
| Evidence | `DELETE /api/v1/evidence?confirm=true` | Owner Policy | Clears owner's saved evidence collection |
| Price Intelligence | `POST /api/v1/price/analyze` | Public | Computes price difference, percentage shift, and increase flag |
| Visual Truth Lens | `POST /api/v1/visual-truth/analyze` | Public | Validates PNG/JPEG/WEBP magic bytes (<= 5 MB), inspects dimensions/metadata, hashes SHA-256, checks submitted claim copy |
| Ethical Mirror | `GET /api/v1/ethical-mirror/criteria` | Public | Returns weighted transparency rubric definitions |
| Ethical Mirror | `POST /api/v1/ethical-mirror/assess` | Public / Optional Bearer | Computes Decision Clarity Score (`0–100`), verified coverage, and host-matched Evidence Studio cross-references |
| Consumer Guardian | `GET /api/v1/guardian/summary` | Owner Policy | Aggregates risk posture, category alerts, recommendations, and saved history |

## Versioning, Security & Logging

- **API Versioning (`HCL Module 6, Row 54`)**: Supports URI path versioning (`/api/v1/...`), `X-Api-Version: 1.0` header versioning, `api-supported-versions` response headers, and backward-compatible default `1.0` unversioned routes.
- **OWASP & Auth (`Module 6 Row 58 & Module 7`)**: PBKDF2 password hashing via ASP.NET Core Identity, short-lived HMAC-SHA256 JWT access tokens (`ClockSkew = 0`), hashed refresh tokens with rotation/reuse revocation, owner-scoped authorization, optimistic concurrency (`RowVersion` -> `409 Conflict` ProblemDetails), and HTTP security headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, `Cache-Control: no-store` on auth routes).
- **Observability (`Module 9`)**: Serilog console + rolling JSON file logs (`Logs/nazarix-.log`) enriched with `X-Correlation-Id` and `TraceId`; secrets, passwords, and tokens are never logged.

## Local Setup & Verification

1. Copy `.env.example` to `.env` and configure `ConnectionStrings__Nazarix` and `Jwt__SigningKey` (32+ bytes). No secrets are stored in `appsettings.json`.
2. Start local SQL Server (`docker compose up -d --wait`) and apply EF Core migrations:
   ```bash
   dotnet ef database update --project src/Nazarix.Infrastructure --startup-project src/Nazarix.Api
   ```
3. Run the API (`http://localhost:5239`, OpenAPI v1 spec at `/openapi/v1.json`):
   ```bash
   dotnet run --project src/Nazarix.Api
   ```
4. Build and test:
   ```bash
   dotnet build Nazarix.sln
   dotnet test Nazarix.sln --no-build
   ```
