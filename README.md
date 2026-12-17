# NAZARIX

**A Dark Pattern Detection and Consumer Awareness Platform**

NAZARIX is a web-based platform designed to help users identify potentially deceptive design patterns (dark patterns) in digital shopping experiences. It provides tools to scan content, review collected evidence, and analyse product pricing.

## Live Demo

- **Frontend:** https://nazarix-rouge.vercel.app/
- **Backend API:** https://nazarix.onrender.com
- **GitHub Repository:** https://github.com/aditiisinghh31/NAZARIX

## Key Features

### 1. Dark Pattern Scanner
Scans submitted content and highlights potential dark patterns, including:

- False Urgency
- Scarcity Pressure
- Social Proof Pressure

The scanner presents detected patterns to help users understand potentially manipulative shopping messages.

### 2. Evidence Vault
Stores scan-related evidence so users can review previously detected patterns. Evidence records can be accessed and reviewed through the application.

### 3. Price Intelligence
Provides price analysis to help users examine product pricing information and understand price differences.

## Technology Stack

### Frontend
- Next.js
- React
- TypeScript
- Tailwind CSS

### Backend
- Python
- FastAPI
- SQLite

### Deployment
- Vercel — Frontend hosting
- Render — Backend hosting

## Project Structure

```text
NAZARIX/
│
├── backend/
│   ├── main.py
│   ├── database.py
│   └── requirements.txt
│
├── frontend/
│   ├── app/
│   │   ├── components/
│   │   │   ├── Scanner.tsx
│   │   │   ├── EvidenceVault.tsx
│   │   │   └── PriceIntelligence.tsx
│   │   └── page.tsx
│   │
│   └── package.json
│
└── README.md
```

## API Endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/health` | Checks backend health |
| POST | `/api/scan` | Scans submitted content |
| GET | `/api/evidence` | Retrieves evidence records |
| POST | `/api/evidence/{record_id}/review` | Updates an evidence review |
| POST | `/api/price/analyze` | Analyses pricing information |

## Local Setup

### 1. Clone the Repository

```bash
git clone https://github.com/aditiisinghh31/NAZARIX.git
cd NAZARIX
```

### 2. Run the Backend

```bash
cd backend
pip install -r requirements.txt
uvicorn main:app --reload
```

The backend will run locally at:

`http://localhost:8000` (legacy FastAPI) or `http://localhost:5239` (NAZARIX ASP.NET Core 10 API).

## Enterprise Edition (`web-angular` + `api-dotnet`)

The primary HCL-aligned NAZARIX implementation lives in [`web-angular/`](./web-angular/README.md) (Angular 22, TypeScript, Bootstrap 5.3.9, Vitest) and [`api-dotnet/`](./api-dotnet/README.md) (ASP.NET Core 10, Clean Architecture, EF Core SQL Server, ASP.NET Core Identity + JWT, Serilog, xUnit + Moq + `WebApplicationFactory`).

### Six Functional Modules

1. **Smart Shopping Scanner (`/scanner`)** — Scans product/checkout copy for urgency, scarcity, social proof, hidden charges, continuity/subscription traps, and confirm-shaming; authenticated users persist findings to SQL Server.
2. **Visual Truth Lens (`/visual-truth-lens`)** — Validates uploaded PNG/JPEG/WEBP captures (`<= 5 MB`), computes SHA-256 checksums, extracts image dimensions/metadata markers, runs deterministic claim rules on user-supplied caption copy, and transparently discloses that automated OCR and vision AI pixel forensics are not enabled.
3. **True Price Simulator (`/price-simulator`)** — Calculates checkout price shifts and percentage increases via `POST /api/v1/price/analyze`.
4. **Ethical Mirror (`/ethical-mirror`)** — Evaluates merchants across 6 evidence-backed transparency criteria (100 points total), reports a **Decision Clarity Score** and **Verified Criteria Coverage (%)**, cross-references host-linked saved findings for signed-in users, and discloses unavailable external crawling/registry lookups.
5. **Consumer Guardian (`/consumer-guardian`)** — Aggregates owner-isolated persisted findings into risk posture, category alerts, deduplicated actionable recommendations, and filterable finding history without fabricating guest alerts.
6. **Evidence & Complaint Studio (`/evidence`)** — Authenticated vault for persisted findings with `rowversion` optimistic concurrency (`409 Conflict` detection), status/severity filtering, and downloadable `.txt` complaint brief and `.json` exports.

### Local Demo Workflow (`web-angular` + `api-dotnet`)

1. Start the ASP.NET Core API from `api-dotnet/` (`dotnet run --project src/Nazarix.Api`, configured with `ConnectionStrings__Nazarix` and `Jwt__SigningKey`).
2. Start the Angular app from `web-angular/` (`npm start`, open `http://localhost:4200`).
3. Verify top-bar health indicator reports **API ONLINE** (`GET /api/v1/health`).
4. Run **Smart Scanner** as a guest with sample checkout copy (`"Only 2 items left! Hurry, a convenience fee applies."`), then click **Sign in to save evidence** to register/log in via `/register` or `/login`.
5. Save findings from **Smart Scanner** and **Visual Truth Lens**, score the merchant in **Ethical Mirror** with the same storefront URL to see host-linked evidence reflected in the **Decision Clarity Score**, review prioritized alerts in **Consumer Guardian**, and triage/export a complaint brief in **Evidence Studio**.

### Docker Compose, CI/CD & Cloud Docs

- **Root Environment Template:** [`.env.example`](./.env.example)
- **Container Stack (Apple Silicon / External SQL):** [`docker-compose.yml`](./docker-compose.yml)
- **Container Stack + Local SQL Server 2022 (`x86-64` / Rosetta):**
  ```bash
  cp .env.example .env
  docker compose -f docker-compose.yml -f docker-compose.x86-sql.yml up -d --build
  ```
- **CI/CD Workflows:** [`.github/workflows/ci.yml`](./.github/workflows/ci.yml) and [`.github/workflows/cd.yml`](./.github/workflows/cd.yml)
- **Production, Migration & Azure Guide:** [`docs/DEPLOYMENT_AND_CLOUD.md`](./docs/DEPLOYMENT_AND_CLOUD.md)
- **HCL Syllabus Tracker:** [`docs/HCL_SYLLABUS_TRACKER.md`](./docs/HCL_SYLLABUS_TRACKER.md)

### 3. Run the Frontend

Open another terminal:

```bash
cd NAZARIX/frontend
npm install
npm run dev
```

The frontend will run locally at:

`http://localhost:3000`

## Purpose

The purpose of NAZARIX is to promote awareness of potentially manipulative user-interface practices in online shopping. It aims to make digital shopping experiences easier to examine and understand.

## Disclaimer

NAZARIX identifies potential indicators of dark patterns. Its results are intended for awareness and informational purposes and should not be treated as definitive proof of deceptive conduct.

---

**Built with the goal of making digital shopping more transparent.**