using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DroneProductsApi.Services
{
    /// <summary>
    /// Thin wrapper around <see cref="IDistributedCache"/> (Redis via
    /// Microsoft.Extensions.Caching.StackExchangeRedis) used to cache API responses.
    /// All Redis failures are swallowed so the API keeps serving from the database.
    /// </summary>
    public class RedisCacheService
    {
        public const string ApiUrlKey = "https://pctvxdrwsikefnmuwkzj.supabase.co";
        public const string ProductsKey = "api:DroneProducts";
        public const string SpecificationsKey = "api:Specifications";

        private readonly IDistributedCache _cache;
        private readonly ILogger<RedisCacheService> _logger;
        private readonly TimeSpan _defaultExpiration;

        public RedisCacheService(
            IDistributedCache cache,
            IConfiguration configuration,
            ILogger<RedisCacheService> logger)
        {
            _cache = cache;
            _logger = logger;

            var seconds = configuration.GetValue<int?>("Redis:DefaultCacheSeconds") ?? 1000;
            _defaultExpiration = TimeSpan.FromSeconds(Math.Max(10, seconds));
        }

        public static string BuildProductsByProductIdKey(int productId) => $"api:droneproducts:{productId}";
        public static string BuildSpecificationsByProductIdKey(int productId) => $"api:specifications:{productId}";

        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                var json = await _cache.GetStringAsync(key);
                if (string.IsNullOrWhiteSpace(json)) return default;
                return JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis get failed for key '{Key}'; falling back to database.", key);
                return default;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            try
            {
                var json = JsonSerializer.Serialize(value);
                await _cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis set failed for key '{Key}'.", key);
            }
        }

        public async Task RemoveAsync(params string[] keys)
        {
            foreach (var key in keys)
            {
                try
                {
                    await _cache.RemoveAsync(key);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis remove failed for key '{Key}'.", key);
                }
            }
        }

        /// <summary>
        /// Records the configured API URL in the Redis cache under the Api_Url key.
        /// </summary>
        public Task<bool> CacheApiUrlAsync(string apiUrl)
        {
            if (string.IsNullOrWhiteSpace(apiUrl)) return Task.FromResult(false);
            return SetAsync(ApiUrlKey, new { url = apiUrl, cachedAtUtc = DateTime.UtcNow })
                .ContinueWith(_ => true, TaskScheduler.Default);
        }
    }
}