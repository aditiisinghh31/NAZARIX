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

`http://127.0.0.1:8000`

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