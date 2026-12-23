# Veyra Online (`play-veyra.online`) — Windows Server Nginx Deployment Guide

Production reverse-proxy bundle for hosting the Veyra Online React SPA (`C:\www\play-veyra\dist`) and `Veyra.Web.Api.exe` (`http://127.0.0.1:5080`) behind Cloudflare on Windows Server.

## 1. Directory Layout on the Server

```text
C:\nginx\
  nginx.exe
  conf\
    nginx.conf                       <-- drop-in from conf\nginx.conf (Flexible)
                                         OR conf\nginx-cloudflare-full-strict.conf (Full Strict)
    ssl\                             <-- Full (Strict) only; NEVER commit/share .key
      play-veyra.online.pem
      play-veyra.online.key
  logs\
  scripts\
    start-nginx.bat
    reload-nginx.bat
    stop-nginx.bat

C:\www\play-veyra\
  dist\                              <-- built frontend static files (index.html, config.js, assets\...)
  api\
    Veyra.Web.Api.exe                <-- published ASP.NET Core API (bound to 127.0.0.1:5080)
  logs\                              <-- API stdout/stderr logs
```

> **Note:** `conf\nginx-cloudflare-full-strict.conf` uses the modern `http2 on;` directive, which requires **Nginx for Windows 1.25.1+** (recommended: latest stable 1.26+).

---

## 2. Install & Configure the API Service

Keep the API bound **strictly to loopback** (`http://127.0.0.1:5080`). Do **not** bind it to `0.0.0.0` or `+:5080`.

1. (Recommended) Download [NSSM](https://nssm.cc/download) and extract `nssm.exe` to `C:\tools\nssm\nssm.exe`.
2. Open **PowerShell as Administrator** and run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\scripts\install-api-service.ps1 `
    -ExePath "C:\www\play-veyra\api\Veyra.Web.Api.exe" `
    -ListenUrl "http://127.0.0.1:5080"
```

If NSSM is absent, the script automatically registers a `SYSTEM` boot-time Scheduled Task with automatic restart and log redirection. To remove later: `.\scripts\install-api-service.ps1 -Uninstall`.

---

## 3. Deploy Nginx

1. Extract official **Nginx for Windows** to `C:\nginx`.
2. Choose **one** SSL mode:
   - **Option A — Cloudflare Flexible (HTTP `:80` origin):**
     Copy `conf\nginx.conf` to `C:\nginx\conf\nginx.conf`.
   - **Option B — Cloudflare Full (Strict) (HTTPS `:443` origin, recommended):**
     1. In Cloudflare Dashboard -> **SSL/TLS -> Origin Server -> Create Certificate**, create a 15-year Origin Certificate covering `play-veyra.online` and `*.play-veyra.online`.
     2. Save the certificate to `C:\nginx\conf\ssl\play-veyra.online.pem` and the private key to `C:\nginx\conf\ssl\play-veyra.online.key`.
     3. Restrict NTFS permissions on `play-veyra.online.key` to `Administrators` and `SYSTEM` only.
     4. Copy `conf\nginx-cloudflare-full-strict.conf` to `C:\nginx\conf\nginx.conf`.
3. Copy `scripts\*.bat` to `C:\nginx\scripts\`.
4. Run `C:\nginx\scripts\start-nginx.bat` (automatically validates with `nginx.exe -t` before starting).
5. To apply future config edits without dropping requests, run `C:\nginx\scripts\reload-nginx.bat`.
6. Optional: register Nginx itself at boot via NSSM or Task Scheduler (`C:\nginx\nginx.exe` with working directory `C:\nginx`).

> **IPv6 note:** If IPv6 is enabled on your Windows Server, uncomment the `listen [::]:80;` (and `listen [::]:443 ssl;`) lines in `nginx.conf`. They are commented out by default so IPv4-only VPS hosts start cleanly.

---

## 4. Cloudflare DNS & Settings

### DNS Records (Proxy status: **Proxied / Orange Cloud**)
| Type | Name | Target | Proxy |
| --- | --- | --- | --- |
| A | `play-veyra.online` | `<YOUR_SERVER_PUBLIC_IP>` | Proxied |
| CNAME (or A) | `www` | `play-veyra.online` | Proxied |
| A | `api` | `<YOUR_SERVER_PUBLIC_IP>` | Proxied |

### SSL/TLS & Speed / Security Settings
- **SSL/TLS Encryption Mode:**
  - Match your chosen config: **Flexible** for `nginx.conf`, or **Full (strict)** for `nginx-cloudflare-full-strict.conf`.
- **Always Use HTTPS:** `ON`
- **Minimum TLS Version:** `TLS 1.2`
- **Speed -> Optimization -> Rocket Loader:** **`OFF`** (Rocket Loader breaks modern ES module/React hydration and runtime `config.js` ordering.)
- **Security -> Bots -> Bot Fight Mode:** **`OFF`** (prevents false-positive JS challenges against API calls and launcher/client probes.)
- **Caching:** Do **not** cache HTML or `/web/api/*` / `api.play-veyra.online`. Add a Cache Rule if desired to bypass cache on `api.play-veyra.online` and `/web/api/*`.

---

## 5. Windows Defender Firewall Rules

1. **Keep port `5080` CLOSED externally!** Verify no inbound Allow rule exists for TCP `5080`.
2. Allow inbound HTTP/HTTPS **only from Cloudflare IP ranges** (strongly recommended so attackers cannot bypass Cloudflare WAF/rate limits or spoof origin traffic):

```powershell
$cfIpv4 = @(
    "103.21.244.0/22","103.22.200.0/22","103.31.4.0/22","104.16.0.0/13",
    "104.24.0.0/14","108.162.192.0/18","131.0.72.0/22","141.101.64.0/18",
    "162.158.0.0/15","172.64.0.0/13","173.245.48.0/20","188.114.96.0/20",
    "190.93.240.0/20","197.234.240.0/22","198.41.128.0/17"
)

# For Flexible mode allow port 80; for Full (Strict) allow 443 (and optionally 80)
New-NetFirewallRule -DisplayName "Nginx HTTP/HTTPS (Cloudflare Only)" `
    -Direction Inbound -Protocol TCP -LocalPort 80,443 `
    -RemoteAddress $cfIpv4 -Action Allow
```

*(Optionally also add Cloudflare IPv6 ranges from `https://www.cloudflare.com/ips-v6` if your server accepts IPv6 origin traffic.)*

---

## 6. Post-Deploy Verification Checklist

```powershell
# 1. Confirm Nginx config syntax
C:\nginx\nginx.exe -p C:\nginx -t

# 2. Confirm API listens ONLY on 127.0.0.1:5080
Get-NetTCPConnection -LocalPort 5080 -State Listen | Select-Object LocalAddress, LocalPort

# 3. Verify canonical redirect & headers through Cloudflare
curl.exe -I https://www.play-veyra.online/
curl.exe -I https://play-veyra.online/
curl.exe -I https://play-veyra.online/config.js

# 4. Verify Swagger is blocked publicly (expect 403)
curl.exe -I https://play-veyra.online/swagger/index.html
curl.exe -I https://api.play-veyra.online/swagger/index.html

# 5. Verify sensitive extensions are blocked (expect 404)
curl.exe -I https://play-veyra.online/.env
curl.exe -I https://play-veyra.online/appsettings.json

# 6. Verify rate limiting returns 429 on excessive auth requests (test safely on staging)
```

---

## 7. Security Notes

- **Real IP & Header Integrity:** `nginx.conf` restores `$remote_addr` exclusively from Cloudflare's official IPv4/IPv6 ranges via `CF-Connecting-IP`, overwrites `X-Forwarded-For` with `$remote_addr`, sets `X-Real-IP`, and prevents forged `X-Forwarded-Proto` values.
- **Keepalive Pool:** `keepalive 64; keepalive_timeout 60s;` on `upstream veyra_api` combined with `proxy_http_version 1.1; proxy_set_header Connection "";` prevents Windows ephemeral port exhaustion (`WSAENOBUFS`).
- **CORS:** Nginx intentionally omits `Access-Control-Allow-Origin` so the backend API does not emit duplicate CORS headers.
- **Secrets:** Never place `.pem`, `.key`, `.env`, or database credentials inside the site root (`C:\www\play-veyra\dist`) or inside this deployment bundle.
