<p align="center">
  <picture>
    <source media="(prefers-color-scheme: light)" srcset="DevSecOpsSaaS/ClientApp/public/logo-horizontal-light.png">
    <img src="DevSecOpsSaaS/ClientApp/public/logo-horizontal-dark.png" alt="DevSecOpsSaaS" width="420">
  </picture>
</p>

<h2 align="center">DevSecOpsSaaS</h2>

<p align="center"><b>A SaaS platform that receives the security scans of your CI/CD pipelines, ranks them using each project's context, alerts the SOC team and records every action.</b></p>

<p align="center">
  <a href="README.md">Version française</a> ·
  <img alt="build" src="https://github.com/elyazghiabdellah05-code/DevSecOpsSaaS/actions/workflows/build.yml/badge.svg">
</p>

End-of-year project · 4IIR · .NET Development module · EMSI

A scanner such as Trivy can report hundreds of findings per build, all looking equally important. DevSecOpsSaaS receives them, computes a **weighted score** (severity × project exposure), removes duplicates, detects what was fixed or came back, and only disturbs the SOC for what matters.

```
The pipeline sends its report with an API key.
The platform scores it, deduplicates it and raises an alert if the threshold is reached.
Telegram notifies the SOC, and the "blocking" answer can fail the build.
The analyst takes the alert over; everything is traced in the audit log.
```

## Four roles, one workspace each

| Role | What they do |
|---|---|
| **Owner** (platform owner) | Creates client organisations and their first Admin, configures Telegram, sees the global history. Signs in with a master key stored outside the database |
| **Admin** | Manages projects, users (by invitation), API keys, scoring settings and the audit log |
| **Developer** | Sees the vulnerabilities of their projects and flags "fix in progress" |
| **SOC analyst** | Filters, takes over and closes alerts, one by one or in bulk |

## Architecture

```mermaid
flowchart LR
  CI["CI/CD pipeline<br/>(GitHub Actions + Trivy)"] -->|"POST /api/Rapports<br/>dso_live_* key"| API
  SPA["React application<br/>(per role)"] -->|"HttpOnly JWT cookie"| API
  subgraph Server["ASP.NET Core (net10.0)"]
    API["REST API + security<br/>(JWT, API key, RBAC)"] --> SVC["Business services<br/>scoring · alerts · audit"]
    SVC --> EF["EF Core<br/>per-organisation filters"]
  end
  EF --> DB[("SQL Server<br/>DevSecOpsDB")]
  SVC -->|"alert"| TG["Telegram Bot API"]
```

The browser only talks to the server, which also serves the compiled interface (`wwwroot`). Every data query is automatically filtered by the user's organisation.

## How a vulnerability is scored

```
real score = raw score (CVSS) × severity factor × exposure factor
```

| Severity | Factor | Exposure | Factor |
|---|---|---|---|
| Low | 1.0 | Internal | 1.0 |
| Medium | 1.5 | Internet | 1.5 |
| High | 2.0 | | |
| Critical | 2.5 | **Alert threshold** | **8** |

Example on an Internet-exposed project: CVSS 9.4, critical severity → 9.4 × 2.5 × 1.5 = **35.25**, an alert is created. Factors and threshold are configurable per organisation.

## What ingestion does

`POST /api/Rapports` runs these steps:

| Step | Outcome |
|---|---|
| API key missing, invalid or revoked | `401` |
| Invalid report (missing tool, score outside 0–10…) | `400` |
| Duplicates inside the report | The highest score is kept |
| New finding | Stored, score computed |
| Previously fixed finding that comes back | Reopened (`VULN_REGRESSION`) |
| Finding absent from the build (same tool) | Set to "fixed" (`VULN_CORRIGEE_AUTO`) |
| Score ≥ threshold | Alert created and Telegram message sent |
| `201` response | Contains `bloquant: true` if any finding reaches the threshold |

## Security

| Measure | Detail |
|---|---|
| **Authentication** | JWT in an `HttpOnly`, `SameSite=Strict` cookie, `Secure` over HTTPS. Separate master key for the Owner |
| **Pipeline keys** | `dso_live_<project>_<secret>`, stored as SHA-256, shown once, revocable |
| **Passwords** | Hashed with BCrypt; 10 characters minimum when accepting an invitation |
| **Sign-in attempts** | 5 attempts per account and IP address, 20 per IP address, then blocked for up to 15 min (`429`). Also applies to the master key |
| **Owner session** | Random token, expires on the server after 4 h, cancelled at sign-out |
| **Isolation** | EF Core global query filters: an organisation never sees another one's data |
| **Access control** | Roles checked server-side, JSON `401` and `403` answers |
| **HTTP headers** | CSP, HSTS, `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Permissions-Policy` |
| **Traceability** | 28 audit codes (sign-ins, keys, alerts, scans…), exportable to CSV |
| **Telegram** | Per-organisation token, encrypted with Data Protection before storage |
| **No secret in the repository** | Keys and token go through .NET *user secrets* |

## Tests

- **103 manual scenarios** (11 families), all passing.
- **67 automated checks** (`npm run test:e2e`, Playwright): public pages at 5 screen widths, route protection, the 4 role journeys, mobile menu, command palette, `403` between roles. All passing.
- **.NET tests** (`dotnet test`, xUnit): attempt limit, Owner session, scoring, isolation between organisations and sign-in routes.
- **GitHub CI**: backend and frontend build, plus .NET tests, on every push (`build.yml`); Trivy scan of the repository (`devsecops-scan.yml`).

## Getting started

### Requirements

| Tool | Version |
|---|---|
| .NET SDK | 10.x (`dotnet --version`) |
| SQL Server | Express, Developer or LocalDB |
| Node.js | 20+ (only to modify the interface or run the tests) |
| VS Code + C# Dev Kit | Recommended |

### First setup from this repository

```powershell
git clone https://github.com/elyazghiabdellah05-code/DevSecOpsSaaS.git
cd DevSecOpsSaaS\DevSecOpsSaaS

# 1. Secrets (never in a repository file)
dotnet user-secrets set "Jwt:Key" "a-random-string-of-at-least-32-characters"
dotnet user-secrets set "SaasOwner:MasterKey" "your-master-key"
# optional: dotnet user-secrets set "Telegram:BotToken" "<BotFather token>"

# 2. Database (adjust the connection string in appsettings.json if needed)
dotnet ef database update

# 3. Run
dotnet run --launch-profile https
```

Open `https://localhost:7263/owner/login`, enter the master key, then create an organisation in the console: it creates its first Admin. Then sign in at `/login`.

If `dotnet ef` is missing: `dotnet tool install --global dotnet-ef`. If the HTTPS certificate is rejected: `dotnet dev-certs https --trust`.

In VS Code, `F5` starts the API; *Terminal > Run Task* offers Vite, interface publishing and the tests.

### Interface (React + Vite)

```powershell
cd DevSecOpsSaaS\ClientApp
npm install
npm run dev        # development server
npm run build      # then copy dist\ into wwwroot (or run publish-spa.ps1)
```

## The demo

1. **Create an API key**: as Admin, go to `/admin/cles-api`, then copy the key right away.
2. **Play the pipeline**:
   ```powershell
   $env:DSO_API_KEY = "dso_live_..."
   .\DevSecOpsSaaS\Scripts\Demo-CiCd-Trivy.ps1
   ```
   Expected: `401`, then `400`, then `201` with `bloquant : True`.
3. **Handle the alert**: as SOC, take it over then close it; the message reaches Telegram if the bot is configured.
4. **Check the trail**: as Admin, go to `/admin/historique`.

## Repository layout

```
DevSecOpsSaaS/
├── DevSecOpsSaaS/          ASP.NET Core server (Controllers, Services, Models, Data, Migrations)
│   ├── ClientApp/          React interface (Vite)
│   ├── wwwroot/            Compiled interface, served by Kestrel
│   ├── Database/           SQL scripts (schema and sample data)
│   └── Scripts/            Pipeline simulator (Demo-CiCd-Trivy.ps1)
├── SecurityAuditTest/      Security audit probe
├── .github/workflows/      build.yml (CI) and devsecops-scan.yml (Trivy + upload to the API)
├── .vscode/                Tasks and debugging
├── docs/                   Context documents
└── e2e-suite.mjs, viewport-audit.mjs, demo-day.mjs, telegram-remote.mjs ...
```

## Limits

- Tested locally; a public deployment needs hosting, a certificate and secret management.
- The Telegram token stored in the database is encrypted with the original machine: it must be entered again on another computer.
- A given bot token can only be polled by one machine at a time (otherwise Telegram answers `409`).
- No login rate limiting and no two-factor authentication yet.
- The `devsecops-scan.yml` workflow only uploads the report when the `DEVSECOPS_API_URL` and `DEVSECOPS_API_KEY` secrets are set, and the API must be reachable from the Internet.

## Authors

| | GitHub |
|---|---|
| **Abdellah El Yazghi** | [@elyazghiabdellah05-code](https://github.com/elyazghiabdellah05-code) |
| **Achraf Nasser-Eddine** | [@achrafnassereddine](https://github.com/achrafnassereddine) |

Module supervised by Mr Nabil El Ouardi.

Educational project. Credentials and sample data are fictitious.
