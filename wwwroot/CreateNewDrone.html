<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Create New Drone</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="
    <!-- toastr notifications -->
    <link href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" rel="stylesheet" />
    <style>
        body { background: linear-gradient(135deg, #1e3c72 0%, #2a5298 100%); min-height: 100vh; padding: 40px 0; }
        .drone-card { border: none; border-radius: 16px; box-shadow: 0 15px 40px rgba(0,0,0,.3); }
        .drone-header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: #fff; border-radius: 16px 16px 0 0; }
        .section-label { font-weight: 700; color: #495057; margin-top: 1.5rem; margin-bottom: .75rem; border-bottom: 2px solid #e9ecef; padding-bottom: .35rem; }
    </style>
</head>
<body>
    <div class="container">
        <div class="row justify-content-center">
            <div class="col-lg-9">
                <div class="card drone-card">
                    <div class="card-body drone-header text-center py-4">
                        <h3 class="mb-1">🚁 Create New Drone</h3>
                        <p class="mb-0 opacity-75">Register a new drone — your login credentials from the order form are cached automatically</p>
                    </div>
                    <div class="card-body p-4">
                        <form id="drone-form">
                            <div class="section-label">🛩️ Drone Details</div>
                            <div class="row">
                                <div class="col-md-8 mb-3">
                                    <label class="form-label" for="name">Drone Name <span class="text-danger">*</span></label>
                                    <input type="text" class="form-control" id="name" required placeholder="e.g. DJI Mini 4 Pro">
                                </div>
                                <div class="col-md-4 mb-3">
                                    <label class="form-label" for="price">Price ($) <span class="text-danger">*</span></label>
                                    <input type="number" class="form-control" id="price" step="0.01" min="0.01" required>
                                </div>
                            </div>
                            <div class="mb-3">
                                <label class="form-label" for="description">Description</label>
                                <textarea class="form-control" id="description" rows="2"></textarea>
                            </div>
                            <div class="row">
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="imageUrl">Image URL</label>
                                    <input type="text" class="form-control" id="imageUrl" placeholder="/css/Drone_1.jpeg">
                                </div>
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="category">Category</label>
                                    <input type="text" class="form-control" id="category" value="Drones">
                                </div>
                            </div>

                            <div class="section-label">🔐 Login Credentials (cached)</div>
                            <div class="row">
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="email">Email <span class="text-danger">*</span></label>
                                    <input type="email" class="form-control" id="email" required placeholder="you@example.com">
                                </div>
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="password">Password <span class="text-danger">*</span></label>
                                    <input type="password" class="form-control" id="password" required>
                                </div>
                            </div>
                            <div class="row">
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="customerName">Full Name</label>
                                    <input type="text" class="form-control" id="customerName">
                                </div>
                                <div class="col-md-6 mb-3">
                                    <label class="form-label" for="phone">Phone</label>
                                    <input type="tel" class="form-control" id="phone">
                                </div>
                            </div>

                            <div class="d-flex gap-2 mt-4">
                                <button type="submit" class="btn btn-primary btn-lg flex-fill">🚀 Create Drone &amp; Cache Credentials</button>
                                <a href="/OrderForm.html" class="btn btn-secondary btn-lg">← Order Form</a>
                            </div>
                            <div id="status" class="alert d-none mt-3" role="alert"></div>
                        </form>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script src="https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <script>
        toastr.options = {
            closeButton: true, progressBar: true, positionClass: 'toast-top-right', timeOut: 5000
        };

        // Base URL of the backend (this same server hosts the API on 5570)
        const API_BASE = window.location.origin;

        // Pre-fill login credentials from localStorage cache (set by OrderForm.html)
        const cached = JSON.parse(localStorage.getItem('droneLoginCache') || 'null');
        if (cached) {
            document.getElementById('email').value = cached.email || '';
            document.getElementById('password').value = cached.password || '';
            document.getElementById('customerName').value = cached.customerName || '';
            document.getElementById('phone').value = cached.phone || '';
        }

        function show(kind, msg) {
            const s = document.getElementById('status');
            s.classList.remove('d-none', 'alert-success', 'alert-danger', 'alert-warning');
            s.classList.add(kind === 'success' ? 'alert-success' : 'alert-danger');
            s.textContent = msg;
            // Mirror every notification as a toastr toast
            if (kind === 'success') toastr.success(msg, 'LoginCache');
            else if (kind === 'warning') toastr.warning(msg, 'LoginCache');
            else toastr.error(msg, 'LoginCache');
        }

        // toastr on page load: show the current cached credentials (if any)
        (async function () {
            const cachedLocal = JSON.parse(localStorage.getItem('droneLoginCache') || 'null');
            if (cachedLocal && cachedLocal.email) {
                try {
                    const res = await fetch(API_BASE + '/api/LoginCache?email=' + encodeURIComponent(cachedLocal.email));
                    if (res.ok) {
                        const c = await res.json();
                        toastr.info('Cached credentials found: ' + c.email + ' (cached ' + new Date(c.cachedAtUtc).toLocaleString() + ')', 'LoginCache');
                    }
                } catch { /* backend not reachable — ignore */ }
            }
        })();

        document.getElementById('drone-form').addEventListener('submit', async function (e) {
            e.preventDefault();
            const btn = e.target.querySelector('button[type=submit]');
            btn.disabled = true;
            show('warning', '⏳ Saving…');

            // 1) Create the drone via the existing products API
            const drone = {
                name: document.getElementById('name').value.trim(),
                price: parseFloat(document.getElementById('price').value) || 0,
                description: document.getElementById('description').value.trim(),
                imageUrl: document.getElementById('imageUrl').value.trim() || '/css/Drone_1.jpeg',
                category: document.getElementById('category').value.trim() || 'Drones',
                isAvailable: true
            };

            try {
                const res = await fetch(API_BASE + '/api/ApiDroneProducts', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(drone)
                });
                if (!res.ok) throw new Error('Drone create failed: ' + res.status);
            } catch (err) {
                show('danger', '❌ ' + err.message);
                btn.disabled = false;
                return;
            }

            toastr.success('Drone "' + drone.name + '" created!', 'CreateNewDrone');

            // 2) Cache the login credentials (server-side LoginCaches table + localStorage web cache)
            const creds = {
                Email: document.getElementById('email').value.trim(),
                Password: document.getElementById('password').value.trim(),
                FullName: document.getElementById('customerName').value.trim(),
                Phone: document.getElementById('phone').value.trim(),
                ProductName: drone.name,
                Source: 'CreateNewDrone'
            };

            try {
                const res = await fetch(API_BASE + '/api/LoginCache', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(creds)
                });
                if (!res.ok) throw new Error('Credential cache failed: ' + res.status);
            } catch (err) {
                show('warning', '⚠️ Drone created but ' + err.message);
                btn.disabled = false;
                return;
            }

            localStorage.setItem('droneLoginCache', JSON.stringify({
                email: creds.Email, password: creds.Password,
                customerName: creds.FullName, phone: creds.Phone
            }));

            show('success', '✅ Drone "' + drone.name + '" created and login credentials cached in DroneProducts.db (LoginCaches table)!');
            toastr.success('Login credentials cached in DroneProducts.db — JSON snapshot updated (/login_cache.json)', 'LoginCache');
            btn.disabled = false;
        });
    </script>
</body>
</html>
