# NAZARIX — Production, Database Migration & Azure Cloud Guide

This guide covers production security configuration, Entity Framework Core database migrations, legacy SQLite import, Docker Compose orchestration, and Azure cloud deployment architecture with cost controls (HCL Modules 18 & 19).

---

## 1. Production Configuration, HTTPS, CORS & Secret Handling

### Reverse-Proxy TLS & Forwarded Headers
- In containerized deployments (`docker-compose.yml` or Azure Container Apps), **TLS termination occurs at the ingress/reverse proxy** (Nginx or cloud ingress), while `nazarix-api` listens internally on HTTP port `8080`.
- `NazarixApiExtensions.cs` enables `ForwardedHeadersMiddleware` (`X-Forwarded-For`, `X-Forwarded-Proto`) controlled by `Http:TrustReverseProxyHeaders` (`true` in `appsettings.Production.json`).
- `Http:RequireHttpsRedirection` and `Http:EnableHsts` default to `false` inside container HTTP mode so internal Docker healthchecks (`curl http://localhost:8080/api/v1/health`) and Nginx `proxy_pass http://nazarix-api:8080/api/` succeed without redirect loops. Set both to `true` when Kestrel terminates TLS directly on a public host.

### CORS Allowlist
- Configured strictly from `Cors:AllowedOrigins` (never wildcard `*` in production):
  - `Cors__AllowedOrigins__0` -> `NAZARIX_FRONTEND_ORIGIN` (e.g., `https://nazarix.yourdomain.com` or `http://localhost:8080`)
- Allowed headers: `Content-Type`, `Accept`, `X-Api-Version`, `Authorization`, `X-Correlation-Id`.
- Allowed methods: `GET`, `POST`, `PATCH`, `DELETE`, `OPTIONS`.

### Secret Handling Rules
- **Never commit** `.env`, `appsettings.*.json` with passwords, or `Jwt__SigningKey` values.
- **Local non-Docker dev:** Use `.NET User Secrets` or gitignored `.env`.
- **Docker Compose:** Copy root [`.env.example`](../.env.example) to `.env` (gitignored) and supply strong values for `NAZARIX_SQL_PASSWORD`, `ConnectionStrings__Nazarix`, and `Jwt__SigningKey` (minimum 32 random bytes).
- **Cloud production:** Store `Jwt__SigningKey` and SQL credentials in **Azure Key Vault** (referenced by Managed Identity) or **Microsoft Entra ID** passwordless SQL authentication.

---

## 2. Database Migration & Startup Guide

### EF Core 10 Code-First Migrations
Migrations live in `api-dotnet/src/Nazarix.Infrastructure/Persistence/Migrations/`:
1. `InitialCreate` — `SavedEvidence` core table
2. `AddIdentityAndEvidenceOwnership` — ASP.NET Core Identity tables, `RefreshTokens`, and `OwnerId` isolation
3. `AddSavedEvidenceRowVersion` — SQL Server `rowversion` optimistic concurrency (`409 Conflict`)
4. `AddAdminAuditAndLegacyTables` — `AuditLogs`, `LegacyImportBatches`, and `LegacyEvidenceRecords`

#### Manual CLI Update
```bash
cd api-dotnet
ConnectionStrings__Nazarix="<your-sql-connection-string>" \
  dotnet ef database update --project src/Nazarix.Infrastructure --startup-project src/Nazarix.Api
```

#### Automatic Startup Migration (Containers)
Set `Database__ApplyMigrationsOnStartup=true` (enabled in `docker-compose.yml` via `NAZARIX_APPLY_MIGRATIONS=true`). On boot, `DatabaseStartupExtensions.ApplyStartupDatabaseTasksAsync` runs `MigrateAsync()` for relational SQL Server providers (skipped automatically for in-memory test providers).

#### Production Idempotent Migration Bundle (`.github/workflows/cd.yml`)
```bash
dotnet ef migrations bundle --project src/Nazarix.Infrastructure --startup-project src/Nazarix.Api --output efbundle --self-contained -r linux-x64
./efbundle --connection "<production-sql-connection-string>"
```

#### Optional Admin Bootstrap (`AdminSeed`)
To create or elevate an initial Admin account without hardcoded passwords in source control, set:
- `AdminSeed__Email`
- `AdminSeed__Password`
- `AdminSeed__DisplayName` (optional)

### Legacy SQLite Migration (`nazarix.db` + `nazarix_backup.db` = 52 Records)
`api-dotnet/tools/Nazarix.DataMigrator` imports both prototype SQLite databases in read-only mode, preserving exact GUIDs, timestamps, and raw metadata without fabricating synthetic users or scans:
```bash
cd api-dotnet
# Dry-run verification (no SQL Server writes)
dotnet run --project tools/Nazarix.DataMigrator -- --dry-run

# Live idempotent import into SQL Server
ConnectionStrings__Nazarix="<your-sql-connection-string>" \
  dotnet run --project tools/Nazarix.DataMigrator

# Rollback a specific import batch if needed
ConnectionStrings__Nazarix="<your-sql-connection-string>" \
  dotnet run --project tools/Nazarix.DataMigrator -- --rollback <batch-guid>
```

---

## 3. Docker Compose Architecture (Local & x86-64)

- **`api-dotnet/Dockerfile`:** Multi-stage build (`.NET 10 SDK` publish -> non-root `aspnet:10.0` runtime with `fonts-noto-core` for Hindi Devanagari PDFs + `tesseract-ocr` `eng`/`hin` + `curl` healthcheck).
- **`web-angular/Dockerfile`:** Multi-stage build (`node:24-alpine` `ng build` -> unprivileged `nginxinc/nginx-unprivileged:1.27-alpine` with security headers, gzip, 6 MB upload limit, `/api/` reverse proxy, and `HEALTHCHECK`).
- **`docker-compose.yml` (Apple Silicon / External SQL):** Orchestrates `nazarix-api` (`5239:8080`) and `nazarix-web` (`8080:8080`) on an isolated `nazarix_network` bridge network, waiting on `nazarix-api` health before starting `nazarix-web`. Connects to Azure SQL or an external x86-64 SQL Server via `ConnectionStrings__Nazarix`.
- **`docker-compose.x86-sql.yml` (SQL Server Container Overlay):** Adds `mcr.microsoft.com/mssql/server:2022-latest` (`platform: linux/amd64`) with persistent volume `nazarix_sql_data` and `sqlcmd` healthcheck.
  ```bash
  cp .env.example .env
  docker compose -f docker-compose.yml -f docker-compose.x86-sql.yml up -d --build
  ```

---

## 4. Azure Deployment Architecture & Cost-Awareness (Module 19)

### Target Architecture
```text
Internet (HTTPS)
   │
   ▼
Azure Container Apps Ingress (TLS Termination, Custom Domain, Scale-to-Zero)
   ├── nazarix-web (Nginx + Angular 22 SPA, port 8080, proxies /api/*)
   └── nazarix-api (.NET 10 LTS + QuestPDF + Tesseract eng+hin, port 8080)
          │
          ├── Managed Identity / Azure Key Vault (Jwt__SigningKey, Secrets)
          └── Azure SQL Database (General Purpose Serverless Free Offer, TLS 1.2+)
```

### Cost-Awareness & Free-Tier Guardrails
1. **Azure SQL Database Free Offer (General Purpose Serverless):**
   - **Included Monthly Allowance:** `100,000 vCore-seconds/month` compute + `32 GB` data storage + `32 GB` backup storage (up to 10 free DBs per eligible subscription; *Azure for Students Starter* is excluded).
   - **Cost Protection Settings:** Configure **Auto-pause delay** (e.g., 15–60 min idle) and set limit behavior to **"Auto-pause the database until next month"** on dev/staging environments to prevent surprise overage charges.
2. **Azure Container Apps (Consumption Plan):**
   - Monthly free grant includes `180,000 vCPU-seconds`, `360,000 GiB-seconds`, and `2,000,000` requests. Configure `minReplicas: 0` on staging to scale to zero when idle.
3. **GitHub Container Registry (`ghcr.io`):**
   - Configured in [`.github/workflows/cd.yml`](../.github/workflows/cd.yml) (triggered manually via `workflow_dispatch` or `v*` release tags) so images are stored cleanly in GHCR without separate Azure Container Registry SKU fees (`~$5/month` saved).
4. **Network & Billing Safeguards:**
   - Enable Azure Budgets & cost alerts at 50% / 80% / 100% thresholds before provisioning resources.
   - Restrict Azure SQL firewall to explicit Container Apps outbound IPs or Private Endpoints in production.
   - Keep `main` branch and existing Vercel/Render prototype (`https://nazarix-rouge.vercel.app/`) untouched until staging smoke tests pass.
