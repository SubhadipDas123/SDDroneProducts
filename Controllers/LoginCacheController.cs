using DroneProductsApi.Data;
using DroneProductsApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DroneProductsApi.Controllers
{
    /// <summary>
    /// Stores and retrieves cached login credentials (LoginCaches table in DroneProducts.db).
    /// Credentials are submitted from OrderForm.html / CreateNewDrone.aspx pages.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class LoginCacheController : ControllerBase
    {
        private readonly DroneDbContext _context;

        public LoginCacheController(DroneDbContext context)
        {
            _context = context;
        }

        // POST: api/LoginCache
        [HttpPost]
        public async Task<IActionResult> Save([FromBody] LoginCache cache)
        {
            if (cache == null || string.IsNullOrWhiteSpace(cache.Email) || string.IsNullOrWhiteSpace(cache.Password))
                return BadRequest(new { message = "Email and Password are required." });

            cache.Email = cache.Email.Trim();
            cache.Password = cache.Password.Trim();
            cache.CachedAtUtc = DateTime.UtcNow;

            // Update the existing cache entry for this email (a cache, not an append log)
            var existing = await _context.LoginCaches.FirstOrDefaultAsync(l => l.Email == cache.Email);
            if (existing != null)
            {
                existing.Password = cache.Password;
                existing.FullName = cache.FullName;
                existing.Phone = cache.Phone;
                existing.Address = cache.Address;
                existing.ProductName = cache.ProductName;
                existing.Quantity = cache.Quantity;
                existing.TotalAmount = cache.TotalAmount;
                existing.Source = cache.Source;
                existing.CachedAtUtc = DateTime.UtcNow;
            }
            else
            {
                _context.LoginCaches.Add(cache);
            }

            await _context.SaveChangesAsync();

            // After every save, share the updated cache as a .json snapshot (mirrors the .db row)
            // and refresh the LoginCache entity definition (models/LoginCache.json)
            var jsonPath = WriteJsonSnapshot();
            UpdateEntityJson(cache);

            return Ok(new
            {
                message = "✅ Login credentials cached successfully (.db entry + .json snapshot).",
                cache.Id,
                cache.Email,
                DbEntry = new { Table = "LoginCaches", Database = "DroneProducts.db", cache.Email, cache.FullName, cache.Source, cache.CachedAtUtc },
                JsonSnapshot = jsonPath
            });
        }

        /// <summary>
        /// Writes the current cache contents to login_cache.json (one snapshot per email entry).
        /// Format: { "database": ..., "table": ..., "cachedAtUtc": ..., "entries": [ ... ] }
        /// </summary>
        private string WriteJsonSnapshot()
        {
            var entries = _context.LoginCaches
                .OrderByDescending(l => l.CachedAtUtc)
                .ToList();

            var snapshot = new
            {
                database = "DroneProducts.db",
                table = "LoginCaches",
                cachedAtUtc = DateTime.UtcNow,
                entries = entries.Select(e => new
                {
                    e.Id,
                    e.Email,
                    e.Password,
                    e.FullName,
                    e.Phone,
                    e.Address,
                    e.ProductName,
                    e.Quantity,
                    e.TotalAmount,
                    e.Source,
                    e.CachedAtUtc
                })
            };

            var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "login_cache.json");
            var json = System.Text.Json.JsonSerializer.Serialize(snapshot,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(path, json);
            return "/login_cache.json";
        }

        /// <summary>
        /// Refreshes models/LoginCache.json with the latest entity values after each save,
        /// so the shared entity file always reflects the newest cache entry.
        /// </summary>
        private void UpdateEntityJson(LoginCache cache)
        {
            var path = Path.Combine(Directory.GetCurrentDirectory(), "models", "LoginCache.json");
            if (!System.IO.File.Exists(path)) return;

            try
            {
                var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path));
                var root = doc.RootElement;

                var updated = new
                {
                    _comment = root.TryGetProperty("_comment", out var c) ? c.GetString() : null,
                    entity = root.TryGetProperty("entity", out var e) ? e.GetString() : null,
                    database = root.TryGetProperty("database", out var d) ? d.GetString() : null,
                    table = root.TryGetProperty("table", out var t) ? t.GetString() : null,
                    api = root.TryGetProperty("api", out var a) ? a.GetString() : null,
                    schema = root.TryGetProperty("schema", out var s) ? (System.Text.Json.JsonElement?)s : null,
                    example = cache,
                    lastUpdatedUtc = DateTime.UtcNow
                };

                var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
                System.IO.File.WriteAllText(path,
                    System.Text.Json.JsonSerializer.Serialize(updated, options));
            }
            catch
            {
                // Entity JSON refresh is best-effort; never block the cache save
            }
        }

        // GET: api/LoginCache            (all)
        // GET: api/LoginCache?email=...  (one)
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string? email)
        {
            if (!string.IsNullOrWhiteSpace(email))
            {
                var one = await _context.LoginCaches.FirstOrDefaultAsync(l => l.Email == email.Trim());
                if (one == null) return NotFound(new { message = $"No cached credentials for '{email}'." });
                return Ok(one);
            }
            return Ok(await _context.LoginCaches.OrderByDescending(l => l.CachedAtUtc).ToListAsync());
        }

        // GET: api/LoginCache/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var cache = await _context.LoginCaches.FindAsync(id);
            if (cache == null) return NotFound();
            return Ok(cache);
        }

        // DELETE: api/LoginCache/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var cache = await _context.LoginCaches.FindAsync(id);
            if (cache == null) return NotFound();
            _context.LoginCaches.Remove(cache);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Cached credentials deleted." });
        }
    }
}
