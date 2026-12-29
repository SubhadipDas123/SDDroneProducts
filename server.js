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

/** Forward the request to the .NET backend and pipe the response back. */
function proxy(req, res) {
  let target;
  try {
    target = new URL(API_TARGET + req.url);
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

/** Serve a file from wwwroot with basic path-traversal protection. */
function serveStatic(req, res, pathname) {
  let rel = decodeURIComponent(pathname || '/');
  if (rel === '/') rel = '/OrderForm.html';

  const filePath = path.normalize(path.join(WWWROOT, rel));
  if (!filePath.startsWith(WWWROOT)) {
    res.writeHead(403, { 'Content-Type': 'text/plain' });
    res.end('Forbidden');
    return;
  }

  let candidate = filePath;
  if (!fs.existsSync(candidate) || fs.statSync(candidate).isDirectory()) {
    // try .html extension (e.g. /Detail -> /Detail.html)
    if (!path.extname(candidate) && fs.existsSync(candidate + '.html')) {
      candidate = candidate + '.html';
    } else {
      candidate = path.join(WWWROOT, 'OrderForm.html'); // SPA-ish fallback
    }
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
    proxy(req, res);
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