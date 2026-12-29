using DroneProductsApi.Data;
using DroneProductsApi.Models;
using DroneProductsApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;

namespace DroneProductsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApiDroneProductsController : ControllerBase
    {
        private readonly DroneDbContext _context;
        private readonly RedisCacheService _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ApiDroneProductsController(
            DroneDbContext context,
            RedisCacheService cache,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _context = context;
            _cache = cache;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        /// <summary>
        /// POST api/apidroneproducts/cache/refresh — hits the configured Api_Url, stores the
        /// response in the Redis cache and upserts the products into the database.
        /// </summary>
        [HttpPost("cache/refresh")]
        public async Task<IActionResult> RefreshFromApiUrl()
        {
            var apiUrl = _configuration["Urls:Api"] ?? $"{Request.Scheme}://{Request.Host}";
            var productsUrl = $"{apiUrl.TrimEnd('/')}/api/ApiDroneProducts";

            await _cache.CacheApiUrlAsync(productsUrl);

            try
            {
                var client = _httpClientFactory.CreateClient();
                using var response = await client.GetAsync(productsUrl);
                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(502, new
                    {
                        message = "Api_Url returned a non-success status.",
                        url = productsUrl,
                        status = (int)response.StatusCode
                    });
                }

                var fetched = await response.Content.ReadFromJsonAsync<List<DroneProduct>>();
                if (fetched == null)
                {
                    return StatusCode(502, new { message = "Api_Url returned no products.", url = productsUrl });
                }

                // Cache the live API response in Redis under the products key.
                await _cache.SetAsync(RedisCacheService.ProductsKey, fetched);

                // Sync the fetched products into the database (insert new, update existing).
                var existing = await _context.DroneProducts.ToDictionaryAsync(p => p.Id);
                var inserted = 0;
                var updated = 0;
                foreach (var product in fetched)
                {
                    if (existing.TryGetValue(product.Id, out var current))
                    {
                        _context.Entry(current).CurrentValues.SetValues(product);
                        updated++;
                    }
                    else
                    {
                        _context.DroneProducts.Add(product);
                        inserted++;
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "✅ Api_Url cached in Redis and database updated.",
                    apiUrl = productsUrl,
                    cacheKey = RedisCacheService.ApiUrlKey,
                    inserted,
                    updated
                });
            }
            catch (Exception ex)
            {
                return StatusCode(502, new { message = "Failed to reach Api_Url.", url = productsUrl, error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DroneProduct>>> GetDroneProducts()
        {
            var cached = await _cache.GetAsync<List<DroneProduct>>(RedisCacheService.ProductsKey);
            if (cached != null)
            {
                return cached;
            }

            var products = await _context.DroneProducts.ToListAsync();
            await _cache.SetAsync(RedisCacheService.ProductsKey, products);
            return products;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<DroneProduct>> GetDroneProduct(int id)
        {
            var cacheKey = RedisCacheService.BuildProductsByProductIdKey(id);
            var cached = await _cache.GetAsync<DroneProduct>(cacheKey);
            if (cached != null)
            {
                return cached;
            }

            var droneProduct = await _context.DroneProducts.FindAsync(id);

            if (droneProduct == null)
            {
                return NotFound();
            }

            await _cache.SetAsync(cacheKey, droneProduct);
            return droneProduct;
        }

        [HttpPost]
        public async Task<ActionResult<DroneProduct>> PostDroneProduct(DroneProduct droneProduct)
        {
            _context.DroneProducts.Add(droneProduct);
            await _context.SaveChangesAsync();
            await InvalidateProductCacheAsync(droneProduct.Id);

            return CreatedAtAction(nameof(GetDroneProduct), new { id = droneProduct.Id }, droneProduct);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutDroneProduct(int id, DroneProduct droneProduct)
        {
            if (id != droneProduct.Id)
            {
                return BadRequest();
            }

            _context.Entry(droneProduct).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DroneProductExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            await InvalidateProductCacheAsync(id);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDroneProduct(int id)
        {
            var droneProduct = await _context.DroneProducts.FindAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }

            _context.DroneProducts.Remove(droneProduct);
            await _context.SaveChangesAsync();
            await InvalidateProductCacheAsync(id);

            return NoContent();
        }

        // ─────────────────────────────────────────────────────────────
        // Bulk inventory operations (used by the Bulk Actions bar in the store)
        // ─────────────────────────────────────────────────────────────

        /// <summary>POST api/apidroneproducts/bulk/delete — removes multiple products</summary>
        [HttpPost("bulk/delete")]
        public async Task<IActionResult> BulkDelete([FromBody] int[] ids)
        {
            if (ids == null || ids.Length == 0) return BadRequest(new { message = "No product ids supplied." });
            var products = await _context.DroneProducts.Where(p => ids.Contains(p.Id)).ToListAsync();
            _context.DroneProducts.RemoveRange(products);
            await _context.SaveChangesAsync();
            await InvalidateProductCacheAsync(ids);
            return Ok(new { deleted = products.Count });
        }

        /// <summary>POST api/apidroneproducts/bulk/price — sets/adjusts price for multiple products</summary>
        [HttpPost("bulk/price")]
        public async Task<IActionResult> BulkUpdatePrice([FromBody] BulkPriceRequest request)
        {
            if (request.Ids == null || request.Ids.Length == 0) return BadRequest(new { message = "No product ids supplied." });
            var products = await _context.DroneProducts.Where(p => request.Ids.Contains(p.Id)).ToListAsync();
            foreach (var product in products)
            {
                product.Price = request.Mode == "percent"
                    ? Math.Round(product.Price * (1 + request.Value / 100m), 2)
                    : request.Value;
            }
            await _context.SaveChangesAsync();
            await InvalidateProductCacheAsync(request.Ids);
            return Ok(new { updated = products.Count });
        }

        /// <summary>POST api/apidroneproducts/bulk/availability — toggles IsAvailable for multiple products</summary>
        [HttpPost("bulk/availability")]
        public async Task<IActionResult> BulkToggleAvailability([FromBody] int[] ids)
        {
            if (ids == null || ids.Length == 0) return BadRequest(new { message = "No product ids supplied." });
            var products = await _context.DroneProducts.Where(p => ids.Contains(p.Id)).ToListAsync();
            foreach (var product in products)
            {
                product.IsAvailable = !product.IsAvailable;
            }
            await _context.SaveChangesAsync();
            await InvalidateProductCacheAsync(ids);
            return Ok(new { updated = products.Count });
        }

        /// <summary>PATCH-style payload for bulk price updates.</summary>
        public class BulkPriceRequest
        {
            public int[] Ids { get; set; } = System.Array.Empty<int>();
            /// <summary>"set" (absolute price) or "percent" (percentage adjustment, can be negative)</summary>
            public string Mode { get; set; } = "set";
            public decimal Value { get; set; }
        }

        private bool DroneProductExists(int id)
        {
            return _context.DroneProducts.Any(e => e.Id == id);
        }

        /// <summary>Drops cached product list/detail entries after a database write.</summary>
        private Task InvalidateProductCacheAsync(params int[] productIds)
        {
            var keys = new List<string> { RedisCacheService.ProductsKey, RedisCacheService.SpecificationsKey };
            foreach (var productId in productIds)
            {
                keys.Add(RedisCacheService.BuildProductsByProductIdKey(productId));
                keys.Add(RedisCacheService.BuildSpecificationsByProductIdKey(productId));
            }
            return _cache.RemoveAsync(keys.ToArray());
        }

        // ─────────────────────────────────────────────────────────────
        // ProductSpecifications endpoints (relations:
        // DroneProduct 1→1..n ProductSpecifications 1→1..n Camera/Battery)
        // ─────────────────────────────────────────────────────────────

        /// <summary>GET api/droneproducts/{productId}/specifications — specs incl. camera & battery (joined via FK)</summary>
        [HttpGet("{productId}/specifications")]
        public async Task<ActionResult<object>> GetSpecifications(int productId)
        {
    var product = await _context.DroneProducts.FindAsync(productId);
    if (product == null) return NotFound($"Product {productId} not found");

    var specs = await _context.ProductSpecifications
        .Include(s => s.DroneProduct)
        .FirstOrDefaultAsync(s => s.DroneProductId == productId);
    if (specs == null) return NotFound($"Specifications for product {productId} not found");

    var camera = await _context.SpecificationCameras
        .FirstOrDefaultAsync(c => c.ProductSpecificationsId == specs.Id);
    var battery = await _context.SpecificationBatteries
        .FirstOrDefaultAsync(b => b.ProductSpecificationsId == specs.Id);

    return Ok(new
    {
        Product = new { product.Id, product.Name, product.Price },
        Specifications = specs,
        Camera = camera,
        Battery = battery
    });
}

/// <summary>GET api/droneproducts/specifications — all specification rows</summary>
[HttpGet("specifications")]
public async Task<ActionResult<IEnumerable<ProductSpecifications>>> GetAllSpecifications()
{
    var cached = await _cache.GetAsync<List<ProductSpecifications>>(RedisCacheService.SpecificationsKey);
    if (cached != null)
    {
        return cached;
    }

    var specifications = await _context.ProductSpecifications
        .Include(s => s.DroneProduct)
        .ToListAsync();

    await _cache.SetAsync(RedisCacheService.SpecificationsKey, specifications);
    return specifications;
}

/// <summary>POST api/droneproducts/{productId}/specifications — create specs for a product</summary>
[HttpPost("{productId}/specifications")]
public async Task<ActionResult<ProductSpecifications>> CreateSpecifications(int productId, ProductSpecifications specs)
{
    var product = await _context.DroneProducts.FindAsync(productId);
    if (product == null) return NotFound($"Product {productId} not found");

    specs.DroneProductId = productId;
    specs.CreatedAt = DateTime.UtcNow;
    specs.UpdatedAt = DateTime.UtcNow;
    _context.ProductSpecifications.Add(specs);
    await _context.SaveChangesAsync();
    await InvalidateProductCacheAsync(productId);
    return CreatedAtAction(nameof(GetSpecifications), new { productId }, specs);
}

/// <summary>PUT api/droneproducts/specifications/{id}</summary>
[HttpPut("specifications/{id}")]
public async Task<IActionResult> UpdateSpecifications(int id, ProductSpecifications specs)
{
    var existing = await _context.ProductSpecifications.FindAsync(id);
    if (existing == null) return NotFound();

    existing.Sensor = specs.Sensor;
    existing.PhotoResolution = specs.PhotoResolution;
    existing.VideoResolution = specs.VideoResolution;
    existing.GimbalType = specs.GimbalType;
    existing.TransmissionSystem = specs.TransmissionSystem;
    existing.MaxTransmissionRange = specs.MaxTransmissionRange;
    existing.LiveViewQuality = specs.LiveViewQuality;
    existing.MaxFlightTime = specs.MaxFlightTime;
    existing.MaxSpeed = specs.MaxSpeed;
    existing.MaxWindResistance = specs.MaxWindResistance;
    existing.ObstacleSensing = specs.ObstacleSensing;
    existing.GNSS = specs.GNSS;
    existing.Weight = specs.Weight;
    existing.OperatingTemperature = specs.OperatingTemperature;
    existing.Description = specs.Description;
    existing.UpdatedAt = DateTime.UtcNow;

    await _context.SaveChangesAsync();
    await InvalidateProductCacheAsync(existing.DroneProductId);
    return NoContent();
}

/// <summary>DELETE api/droneproducts/specifications/{id}</summary>
[HttpDelete("specifications/{id}")]
public async Task<IActionResult> DeleteSpecifications(int id)
{
    var specs = await _context.ProductSpecifications.FindAsync(id);
    if (specs == null) return NotFound();

    _context.ProductSpecifications.Remove(specs);
    await _context.SaveChangesAsync();
    await InvalidateProductCacheAsync(specs.DroneProductId);
    return NoContent();
}

/// <summary>GET api/droneproducts/specifications/{specId}/camera</summary>
[HttpGet("specifications/{specId}/camera")]
public async Task<ActionResult<SpecificationCamera>> GetCamera(int specId)
{
    var camera = await _context.SpecificationCameras
        .FirstOrDefaultAsync(c => c.ProductSpecificationsId == specId);
    if (camera == null) return NotFound();
    return camera;
}

        /// <summary>GET api/droneproducts/specifications/{specId}/battery</summary>
        [HttpGet("specifications/{specId}/battery")]
        public async Task<ActionResult<SpecificationBattery>> GetBattery(int specId)
        {
            var battery = await _context.SpecificationBatteries
                .FirstOrDefaultAsync(b => b.ProductSpecificationsId == specId);
            if (battery == null) return NotFound();
            return battery;
        }
    }
}
