# Veyra Online Website

Official web portal for **Veyra Online** (`https://play-veyra.online`).

## Repository Structure

- **`frontend/`** — Vue 3 + TypeScript + Vite + Three.js portal (rankings, live 3D character viewer & paperdoll, uniques board, drop tracker, alchemy lab, build planner, downloads, Discord widget, admin & reseller dashboards, multi-language i18n).
- **`backend/`** — .NET 10 Minimal API + Dapper (`Veyra.Web.Api`, `Application`, `Domain`, `Infrastructure`, `Tests`).
- **`sql/`** — Database schema and seed scripts for the web tables (`Web.*`).
- **`deploy/nginx/`** — Windows Nginx configurations (standard & Cloudflare Full Strict) and service/install scripts.

## Setup

### Backend (`backend/`)
1. Copy `backend/src/Veyra.Web.Api/appsettings.example.json` to `backend/src/Veyra.Web.Api/appsettings.json`.
2. Fill in your SQL Server connection strings, JWT signing key, SMTP credentials, and allowed origins.
3. Run tests and publish:
   ```powershell
   dotnet test backend/tests/Veyra.Web.Tests/Veyra.Web.Tests.csproj
   dotnet publish backend/src/Veyra.Web.Api/Veyra.Web.Api.csproj -c Release -o backend/publish
   ```

### Frontend (`frontend/`)
1. Install dependencies and build:
   ```powershell
   cd frontend
   npm install
   npm run build
   ```
2. Update `public/config.js` on the server if you need a custom API/asset base URL.

## Excluded Large Assets

Extracted SRO client asset packs are excluded from Git via `.gitignore` and deployed separately to `C:\www\play-veyra\dist\assets\`:
- `frontend/public/assets/models/` (~250 MB, 3D glTF character/weapon/armor/avatar models)
- `frontend/public/assets/images/sro/` (~42 MB, item/skill/UI icons)
- `frontend/public/assets/images/webmall/` (~56 MB, webmall icons)

Secrets (`appsettings.json`, `appsettings.*.json`, `.env`, keys/certs), build outputs (`dist/`, `publish/`, `bin/`, `obj/`, `node_modules/`), and deploy ZIPs (`deploy/*.zip`) are also ignored.
