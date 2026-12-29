/**
 * Hostinger Node.js entry point for the Drone Products Store.
 *
 * Zero external dependencies — uses only Node's built-in http/fs/path modules,
 * so it runs even if `npm install` is skipped on the hosting plan.
 *
 *  - Serves the static frontend from ./wwwroot (OrderForm.html, Detail.html, ...)
 *  - Reverse-proxies  /api/*, /DroneProducts/*, /Payment/*  to the .NET backend
 *    (API_TARGET env var, default http://localhost:5570)
 *  - Exposes /healthz for the Hostinger health check
 *
 * Hostinger sets process.env.PORT for the Node app (default 3000 locally).
 * The .NET backend runs as a separate process on port 5570
 * (see deploy/README-HOSTINGER.md).
 */
const http = require('http');
const https = require('https');
const fs = require('fs');
const path = require('path');
const { URL } = require('url');

const PORT = parseInt(process.env.PORT || '3000', 10);
const API_TARGET = (process.env.API_TARGET || 'http://localhost:5570').replace(/\/+$/, '');
const WWWROOT = path.join(__dirname, 'wwwroot');
// Static files are served from wwwroot first, then the repo root (so root-level
// pages like Detail.html / CreateNewDrone.aspx resolve when uploaded as-is).
const STATIC_ROOTS = [WWWROOT, __dirname];

const MIME = {
  '.html': 'text/html; charset=utf-8',
  '.htm': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.ts': 'text/plain; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.gif': 'image/gif',
  '.svg': 'image/svg+xml',
  '.ico': 'image/x-icon',
  '.webp': 'image/webp',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
  '.txt': 'text/plain; charset=utf-8'
};

const PROXY_PREFIXES = ['/api/', '/DroneProducts/', '/Payment/'];

function isProxyPath(pathname) {
  return PROXY_PREFIXES.some((p) => pathname === p.slice(0, -1) || pathname.startsWith(p));
}

function isHealth(pathname) {
  return pathname === '/healthz';
}

/** Forward the request to the .NET backend and pipe the response back.
 *  targetPath overrides req.url (used so "/" proxies to the DroneProducts homepage).
 *  If the backend is unreachable and fallbackRel is given, serve that static file. */
function proxy(req, res, targetPath, fallbackRel) {
  const upstreamPath = targetPath || req.url;
  let target;
  try {
    target = new URL(API_TARGET + upstreamPath);
  } catch (e) {
    res.writeHead(502, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ error: 'Bad API_TARGET', apiTarget: API_TARGET }));
    return;
  }

  const lib = target.protocol === 'https:' ? https : http;

  // Hostinger terminates TLS in front of Node and forwards the public host in
  // X-Forwarded-Host / X-Forwarded-Proto. Pass those through so the .NET backend
  // builds Stripe success/cancel URLs for https://sddroneproducts.com.
  const headers = { ...req.headers, host: target.host };
  if (!headers['x-forwarded-host'] && req.headers.host) {
    headers['x-forwarded-host'] = req.headers.host;
  }
  if (!headers['x-forwarded-proto']) {
    headers['x-forwarded-proto'] =
      (req.headers['x-forwarded-proto'] || (req.socket && req.socket.encrypted ? 'https' : 'http')).split(',')[0].trim();
  }
  delete headers['content-length'];

  const upstream = lib.request(
    {
      protocol: target.protocol,
      hostname: target.hostname,
      port: target.port || (target.protocol === 'https:' ? 443 : 80),
      method: req.method,
      path: target.pathname + target.search,
      headers,
      timeout: 60000
    },
    (uRes) => {
      res.writeHead(uRes.statusCode || 502, uRes.headers);
      uRes.pipe(res);
    }
  );

  upstream.on('timeout', () => {
    upstream.destroy();
    if (!res.headersSent) {
      res.writeHead(504, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({ error: 'Backend API timed out', apiTarget: API_TARGET }));
    }
  });

  upstream.on('error', (err) => {
    if (!res.headersSent) {
      // Backend down: serve the bundled static fallback (JSON or page) if given.
      if (fallbackRel && fallbackRel.startsWith('json:')) {
        serveJsonFallback(res, fallbackRel.slice(5), target.pathname);
        return;
      }
      if (fallbackRel) {
        serveStatic(req, res, fallbackRel);
        return;
      }
      res.writeHead(502, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({
        error: 'Backend API is unreachable',
        apiTarget: API_TARGET,
        detail: err && err.message ? err.message : String(err)
      }));
    }
  });

  req.pipe(upstream);
}

/** Serve the bundled product catalog JSON (offline fallback for /api/ApiDroneProducts).
 *  Supports /api/ApiDroneProducts and /api/ApiDroneProducts/{id}. */
function serveJsonFallback(res, relPath, requestPath) {
  const file = path.join(WWWROOT, relPath);
  let body;
  try {
    body = fs.readFileSync(file, 'utf8');
  } catch (e) {
    res.writeHead(404, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({ error: 'Fallback data not found', file: relPath }));
    return;
  }

  // /api/ApiDroneProducts/{id} -> single product from the array
  const m = requestPath.match(/\/api\/apidroneproducts\/(\d+)$/i);
  if (m) {
    try {
      const list = JSON.parse(body);
      const one = list.find((p) => String(p.id) === m[1]);
      if (one) {
        res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
        res.end(JSON.stringify(one));
        return;
      }
      res.writeHead(404, { 'Content-Type': 'application/json' });
      res.end(JSON.stringify({ error: 'Product not found', id: m[1] }));
      return;
    } catch (e) { /* fall through to raw body */ }
  }

  res.writeHead(200, {
    'Content-Type': 'application/json; charset=utf-8',
    'X-Data-Source': 'static-fallback'
  });
  res.end(body);
}

/** Serve a file from wwwroot (or the repo root) with path-traversal protection. */
function serveStatic(req, res, pathname) {
  let rel = decodeURIComponent(pathname || '/');
  if (rel === '/') rel = '/OrderForm.html';
  // Reject any attempt to escape the static roots.
  rel = rel.replace(/\\/g, '/').replace(/\.\.\//g, '');

  let candidate = null;
  for (const root of STATIC_ROOTS) {
    const base = path.normalize(path.join(root, rel));
    if (!base.startsWith(root)) continue;

    let c = base;
    if (!fs.existsSync(c) || fs.statSync(c).isDirectory()) {
      // try .html extension (e.g. /Detail -> /Detail.html)
      if (!path.extname(c) && fs.existsSync(c + '.html')) {
        c = c + '.html';
      } else {
        continue;
      }
    }
    candidate = c;
    break;
  }

  if (!candidate) {
    // SPA-ish fallback: OrderForm.html from wwwroot
    candidate = path.join(WWWROOT, 'OrderForm.html');
  }

  if (!fs.existsSync(candidate)) {
    res.writeHead(404, { 'Content-Type': 'text/plain' });
    res.end('Not found');
    return;
  }

  const ext = path.extname(candidate).toLowerCase();
  res.writeHead(200, {
    'Content-Type': MIME[ext] || 'application/octet-stream',
    'Cache-Control': ext === '.html' ? 'no-cache' : 'public, max-age=3600'
  });
  fs.createReadStream(candidate).pipe(res);
}

const server = http.createServer((req, res) => {
  const parsed = new URL(req.url, 'http://localhost');
  const pathname = parsed.pathname;

  if (isHealth(pathname)) {
    res.writeHead(200, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify({
      status: 'ok',
      service: 'drone-products-store',
      timestamp: new Date().toISOString(),
      apiTarget: API_TARGET
    }));
    return;
  }

  if (isProxyPath(pathname)) {
    // The product catalog has a bundled JSON fallback so the hosted site
    // (Hostinger, without the .NET backend) still renders the Detail page.
    if (/^\/api\/apidroneproducts(\/\d+)?$/i.test(pathname) && (req.method === 'GET' || req.method === 'HEAD')) {
      proxy(req, res, undefined, 'json:data/droneproducts.json');
      return;
    }
    proxy(req, res);
    return;
  }

  // Homepage → the product detail page (Detail.html, also served by the .NET
  // backend at /Detail.html). Proxies to the backend when it is reachable and
  // falls back to the static Detail.html file when the backend is offline.
  if (pathname === '/' || pathname === '/index.html' || pathname === '/Detail' || pathname === '/Home') {
    proxy(req, res, '/Detail.html', '/Detail.html');
    return;
  }

  if (req.method !== 'GET' && req.method !== 'HEAD') {
    res.writeHead(405, { 'Content-Type': 'text/plain' });
    res.end('Method Not Allowed');
    return;
  }

  serveStatic(req, res, pathname);
});

server.listen(PORT, () => {
  console.log(`🚁 Drone Products Store listening on http://0.0.0.0:${PORT}`);
  console.log(`   wwwroot: ${WWWROOT}`);
  console.log(`   API proxy: /api/* -> ${API_TARGET}`);
});