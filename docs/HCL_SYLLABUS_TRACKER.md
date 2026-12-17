# NAZARIX — HCL Syllabus Implementation Tracker

Branch: `nazarix-hcl` (original `main` branch with `frontend/` & `backend/` remains preserved and untouched).

---

## Core Platform Modules Summary

| Module | Scope | Status | Primary Artifacts & Verification |
|---|---|---|---|
| **Module 1–5** | Angular 22 + Bootstrap 5 UI, Overview, Smart Scanner, True Price & What-If Simulator, Visual Truth Lens (Magic-byte + SHA-256 + Tesseract `eng+hin` OCR), Ethical Mirror, Consumer Guardian | **Completed** | `web-angular/src/app/`, `Nazarix.Application/Services/`, 43 Vitest tests passing |
| **Module 6–7** | ASP.NET Core 10 Clean Architecture, API Versioning (`/api/v1/*`), Identity + JWT + Refresh Token Rotation, RBAC (`Consumer`, `Reviewer`, `Admin`), Owner Isolation & `rowversion` Concurrency | **Completed** | `Nazarix.Api/`, `Nazarix.Infrastructure/Identity/`, `AdminController`, `/admin` UI |
| **Module 8** | SQL Server + EF Core 10 Code-First Migrations (4 migrations) + 52-record SQLite `Nazarix.DataMigrator` | **Completed** | `Persistence/Migrations/`, `tools/Nazarix.DataMigrator/` (46 + 6 = 52 verified) |
| **Module 9** | Serilog Structured Logging, `X-Correlation-Id`, Global Exception Handling, OWASP Security Headers, Audit Logs | **Completed** | `Middleware/`, `AuditLog.cs`, `LoggingConfigurationTests.cs` |
| **Module 10–11** | English & Hindi UI Localization (`I18nService`) + Bilingual QuestPDF Report Generation (`en`, `hi`, `bilingual`) | **Completed** | `i18n.service.ts`, `QuestPdfEvidenceReportGenerator.cs`, `EvidenceReportServiceTests.cs` |
| **Module 12–17** | xUnit Unit Tests (`46`), Integration & `WebApplicationFactory` & SQL Server `Testcontainers` Tests (`14`), Angular Vitest Suite (`43`) | **Completed** | `api-dotnet/tests/`, `web-angular/src/**/*.spec.ts` |

---

## Module 18: Docker & CI/CD (Rows 137–140)

| Row | Syllabus Topic | Status | Implementation & Verification Evidence |
|---|---|---|---|
| **Row 137** | **Multi-stage Dockerfiles (`web-angular` & `api-dotnet`)** | **Completed** | `api-dotnet/Dockerfile` (`.NET 10 SDK` build -> non-root `aspnet:10.0` runtime with `fonts-noto-core`, `tesseract-ocr-eng`, `tesseract-ocr-hin`, `HEALTHCHECK`); `web-angular/Dockerfile` (`node:24-alpine` build -> `nginx-unprivileged:1.27-alpine` with `HEALTHCHECK`). Both images built and verified. |
| **Row 138** | **Docker Compose Full-Stack Orchestration, Volumes, Healthchecks & Networking** | **Completed** | Root `docker-compose.yml` + `docker-compose.x86-sql.yml` + `.env.example` defining `nazarix_network` bridge, `nazarix_sql_data` persistent volume, `sqlcmd` / `curl` / `wget` health checks, `service_healthy` startup ordering, and live stack verification. |
| **Row 139** | **GitHub Actions CI Workflow (Restore, Build, Test, Docker Packaging)** | **Completed** | `.github/workflows/ci.yml` running .NET 10 Release restore/build/unit+Testcontainers integration tests, Node 24 Angular `npm ci`/Vitest/`ng build`, Compose config validation, and Docker image builds (green CI verified on GitHub `nazarix-hcl`). |
| **Row 140** | **Production Configuration, HTTPS/Reverse-Proxy, CORS, Secrets & CD Workflow** | **Completed** | `appsettings.Production.json`, `ForwardedHeaders` + config-driven `Http:RequireHttpsRedirection`/`EnableHsts` in `NazarixApiExtensions.cs`, explicit `Cors:AllowedOrigins`, Nginx security headers/gzip/upload sizing in `web-angular/nginx.conf`, and `.github/workflows/cd.yml` (GHCR multi-arch publish + EF SQL migration bundle). |

---

## Module 19: Cloud Awareness & Deployment Readiness (Rows 142–143)

| Row | Syllabus Topic | Status | Implementation & Remaining Blocker |
|---|---|---|---|
| **Row 142** | **Azure Cloud Architecture & Database Migration Strategy** | **Completed (Docs & Config)** | `docs/DEPLOYMENT_AND_CLOUD.md` documents Azure Container Apps + GHCR + Azure SQL Database Serverless + Key Vault/Managed Identity architecture, Apple Silicon (`arm64`) external-SQL strategy, EF Core `efbundle`, and 52-record `Nazarix.DataMigrator`. |
| **Row 143** | **Cloud Cost-Awareness, Free-Tier Guardrails & Live Deployment** | **Docs Completed / Live Cloud Blocked by Account** | Cost-awareness documented (`Azure SQL Free Offer` `100,000 vCore-sec/mo` + `32 GB`, auto-pause, `Container Apps` scale-to-zero, billing alerts). **Blocker for live public Azure provisioning:** `az account show` verified `No subscriptions found for aditikamal04@gmail.com` — user confirmed Option 2 (no paid subscription/billing creation). |
