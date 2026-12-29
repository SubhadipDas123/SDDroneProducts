# Hostinger deployment — https://sddroneproducts.com

This guide wires the app to the Hostinger domain **`https://sddroneproducts.com`**
(and `https://www.sddroneproducts.com`). DNS for the domain is already on
Hostinger (`sddroneproducts.com` → A record, `www` → CNAME to `.cdn.hstgr.net`).

## Architecture

```
 Browser
   │  https://sddroneproducts.com
   ▼
 Hostinger Node.js app (server.js — zero dependencies)
   │  serves ./wwwroot (OrderForm.html, Detail.html, js/, css/)
   │  proxies /api/*, /DroneProducts/*, /Payment/*  ──►  .NET 6 API (Kestrel, :5570)
   ▼
 Stripe (test mode) + Supabase Postgres (or local SQLite fallback)
```

Hostinger's Node runner provides `PORT`; `server.js` listens on it and forwards
`X-Forwarded-Host` / `X-Forwarded-Proto`, so the .NET API builds Stripe
`success_url` / `cancel_url` as `https://sddroneproducts.com/...`.

## 1. Hostinger hPanel — Node.js app

1. **Websites → sddroneproducts.com → Node.js** (or *Advanced → Node.js*)
2. Set:
   - **Application root**: the folder containing `server.js` (e.g. `public_html` or `nodejs`)
   - **Application startup file**: `server.js`
   - **Node version**: 18 or newer
   - **Environment variables**:
     ```
     PORT=<provided by Hostinger — leave unset if auto>
     API_TARGET=http://127.0.0.1:5570
     ```
3. Deploy the files:
   - `package.json`
   - `server.js`
   - the `wwwroot/` folder (OrderForm.html, Detail.html, js/, css/, images/)
4. Remove or disable Hostinger's **"Coming soon" / default index.php** page so
   the Node app serves `/` (currently the domain shows the parked page).

> If your plan only offers **static/PHP hosting** (no Node.js runner), the
> static pages in `wwwroot/` can still be served directly, but the `/api/*`
> calls need the .NET backend reachable — see step 2. Hostinger shared hosting
> does not run .NET 6 natively; run the API on a Linux/Windows VPS or a
> Docker/Node-capable plan.

## 2. Run the .NET 6 API (`DroneProductsApi`)

Run it as a process listening on `:5570` (same machine as the Node app):

```bash
# publish once
dotnet publish DroneProductsApi.csproj -c Release -o /tmp/drone-api

# start (production)
ASPNETCORE_ENVIRONMENT=Production \
ASPNETCORE_URLS=http://127.0.0.1:5570 \
USE_POSTGRES=true \
dotnet /tmp/drone-api/DroneProductsApi.dll
```

Environment for production (`ASPNETCORE_ENVIRONMENT=Production`):

| Variable | Value |
|---|---|
| `ASPNETCORE_URLS` | `http://127.0.0.1:5570` |
| `Urls__Api` | `https://sddroneproducts.com` |
| `Urls__Frontend` | `https://sddroneproducts.com` |
| `Urls__Backend` | `https://sddroneproducts.com` |
| `Urls__Stripe` | `https://sddroneproducts.com` |
| `CORS__AllowedOrigins__*` | includes `https://sddroneproducts.com` and `https://www.sddroneproducts.com` |
| `ConnectionStrings__DefaultConnection` | Supabase Postgres (uses `${SUPABASE_DB_PASSWORD}`) |

These are already set in `appsettings.json` and `.env`. The API also accepts the
real Stripe secret key from the `PaymentApiKeys` table (test key seeded).

## 3. Stripe settings for the domain

- In **Stripe Dashboard → Settings → Payment links / Checkout**: add
  `https://sddroneproducts.com` (and `www`) to the allowed domains / success URLs.
- Checkout sessions created by the API use the forwarded host, so the return URLs
  become:
  - Success: `https://sddroneproducts.com/DroneProducts/Success?session_id={CHECKOUT_SESSION_ID}`
  - Cancel:  `https://sddroneproducts.com/DroneProducts/Cancel`

## 4. DNS records (Hostinger hPanel → Domains → DNS Zone)

Already pointing at Hostinger — keep these:

| Type | Name | Value |
|---|---|---|
| A | `@` | Hostinger shared IP |
| CNAME | `www` | `www.sddroneproducts.com.cdn.hstgr.net` |

To point the domain at a **different host/VPS** instead, replace the `@` A
record and the `www` CNAME with that host's IP/domain. SSL for
`https://sddroneproducts.com` is issued by Hostinger automatically (Let's Encrypt
or free SSL) once the site is active.

## 5. Verify

```bash
curl -I https://sddroneproducts.com/                      # 200 → OrderForm.html
curl -s https://sddroneproducts.com/healthz               # {"status":"ok",...}
curl -s https://sddroneproducts.com/api/ApiDroneProducts  # JSON product list
# sample test order (test mode)
curl -s -X POST "https://sddroneproducts.com/api/DroneBuyoutTests/sample-order?droneId=1&quantity=1"
```

Local smoke test of the same Node proxy (before deploying):

```bash
PORT=3000 API_TARGET=http://localhost:5570 node server.js
# then open http://localhost:3000/Detail.html and click a "🧪 Sample Test Order" button
```