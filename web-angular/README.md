# NAZARIX Web Application (`web-angular`)

Angular 22 + TypeScript + Bootstrap 5.3.9 consumer intelligence frontend for **NAZARIX**.

## Workspace Modules & Routes

| Route | Module | Access | Description |
|---|---|---|---|
| `/overview` | Intelligence Overview | Public | Entry workspace linking all 6 NAZARIX consumer protection modules |
| `/scanner` | Smart Shopping Scanner | Public (save requires sign-in) | Client-side dark-pattern detector (`URG-001`, `SCA-001`, `SOC-001`, `CHG-001`, `SUB-001`, `CHO-001`) with Reactive Forms validation |
| `/visual-truth-lens` | Visual Truth Lens | Public (save requires sign-in) | Validated PNG/JPEG/WEBP evidence upload (`<= 5 MB`), binary header & metadata summary, promotional claim matching, explicit OCR/vision-AI availability disclosure |
| `/price-simulator` | True Price Simulator | Public | Compares advertised vs checkout price via `POST /api/v1/price/analyze` |
| `/ethical-mirror` | Ethical Mirror | Public (optional Bearer enrichment) | 6-criterion transparency rubric calculating Decision Clarity Score (`0–100`) and Verified Criteria Coverage (`%`) |
| `/consumer-guardian` | Consumer Guardian | Public notice / Auth feed | Owner-isolated risk posture, grouped category alerts, actionable recommendations, and filterable saved finding history |
| `/evidence` | Evidence & Complaint Studio | Authenticated (`authGuard`) | Persisted finding triage with `rowversion` concurrency handling and `.txt` / `.json` complaint export |
| `/login`, `/register` | Identity | Public | JWT login and account registration integrated with `authInterceptor` and `errorInterceptor` |

## Configuration & Commands

- API base URL is configured via `src/environments/environment.development.ts` (`http://localhost:5239`) and `src/environments/environment.ts`, plus `proxy.conf.json` for `ng serve`.
- Production build (lazy-loaded module routes + modular Bootstrap 5.3.9 SCSS):
  ```bash
  npm run build
  ```
- Development server (`http://localhost:4200`):
  ```bash
  npm start
  ```
- Unit test suite (Vitest):
  ```bash
  npx ng test --watch=false
  ```
