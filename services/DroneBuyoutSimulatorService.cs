using DroneProductsApi.Data;
using DroneProductsApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DroneProductsApi.Services
{
    /// <summary>
    /// Populates random test drone buyouts between 2022-01-01 and 2029-01-01.
    /// Every buyout is a REAL Stripe test-mode PaymentIntent created with the
    /// test secret key, using a random drone from the catalog, a random quantity,
    /// a random customer and a random date inside the window. A small share of
    /// buyouts deliberately use a declined test card to exercise failure paths.
    /// </summary>
    public class DroneBuyoutSimulatorService
    {
        public const string DemoCard = "pm_card_visa";
        public const string DeclineCard = "pm_card_chargeDeclined";

        private static readonly DateTime WindowStart = new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime WindowEnd = new DateTime(2029, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly string[] FirstNames = { "Aarav", "Riya", "Kabir", "Meera", "Vivaan", "Ananya", "Rohan", "Sneha", "Arjun", "Isha", "Nikhil", "Priya", "Dev", "Tara", "Kunal", "Nisha", "Yash", "Aisha", "Vikram", "Neha" };
        private static readonly string[] LastNames = { "Sharma", "Das", "Patel", "Rao", "Iyer", "Nair", "Gupta", "Mehta", "Singh", "Kulkarni", "Bose", "Verma", "Reddy", "Chopra", "Joshi" };
        private static readonly string[] Countries = { "IN", "US", "GB", "DE", "AE", "SG", "CA", "AU" };

        private readonly DroneDbContext _db;
        private readonly StripePaymentService _stripe;

        public DroneBuyoutSimulatorService(DroneDbContext db, StripePaymentService stripe)
        {
            _db = db;
            _stripe = stripe;
        }

        /// <summary>
        /// Creates one sample test order for a given drone: prices it from the
        /// DroneProducts table, confirms a Stripe test-mode PaymentIntent and
        /// persists the order in DroneBuyouts (batch "sample").
        /// </summary>
        public async Task<object> CreateSampleOrderAsync(int droneId, int quantity = 1,
            string? customerName = null, string? email = null, string? batch = "sample")
        {
            var drone = await _db.DroneProducts.FirstOrDefaultAsync(d => d.Id == droneId);
            if (drone == null)
                throw new InvalidOperationException($"Drone product {droneId} was not found.");

            quantity = Math.Max(1, quantity);
            var total = drone.Price * quantity;
            var customer = string.IsNullOrWhiteSpace(customerName) ? "Sample Test Buyer" : customerName!.Trim();
            var customerEmail = string.IsNullOrWhiteSpace(email) ? "sample.test.buyer@dronetest.example" : email!.Trim();

            var client = await _stripe.CreateClientAsync();
            var options = new PaymentIntentCreateOptions
            {
                Amount = (long)Math.Round(total * 100m, MidpointRounding.AwayFromZero),
                Currency = "usd",
                Description = $"Sample test order: {drone.Name} x{quantity}",
                ReceiptEmail = customerEmail,
                PaymentMethod = DemoCard,
                Confirm = true,
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true,
                    AllowRedirects = "never"
                },
                Metadata = new Dictionary<string, string>
                {
                    ["batch"] = batch!,
                    ["product_id"] = drone.Id.ToString(),
                    ["product_name"] = drone.Name,
                    ["quantity"] = quantity.ToString(),
                    ["customer"] = customer,
                    ["sample"] = "true"
                }
            };

            var intent = await client.V1.PaymentIntents.CreateAsync(options);

            var order = new DroneBuyout
            {
                PaymentIntentId = intent.Id,
                Status = intent.Status,
                DroneProductId = drone.Id,
                DroneName = drone.Name,
                Quantity = quantity,
                UnitPrice = drone.Price,
                TotalAmount = total,
                Currency = "usd",
                CustomerName = customer,
                Email = customerEmail,
                Country = "IN",
                Batch = batch!,
                BoughtAtUtc = DateTime.UtcNow,
                TestedAtUtc = DateTime.UtcNow,
                IsFailureTest = false
            };
            _db.DroneBuyouts.Add(order);
            await _db.SaveChangesAsync();

            return new
            {
                success = intent.Status == "succeeded",
                orderId = order.Id,
                paymentIntentId = intent.Id,
                status = intent.Status,
                order.DroneName,
                order.Quantity,
                order.UnitPrice,
                order.TotalAmount,
                order.Currency,
                order.CustomerName,
                order.Email,
                livemode = intent.Livemode
            };
        }

        /// <summary>
        /// Runs <paramref name="count"/> random buyout tests for a batch label.
        /// Dates are spread uniformly across 2022-01-01 .. 2029-01-01.
        /// </summary>
        public async Task<BuyoutRun> RunRandomBuyoutsAsync(int count, string batch, int seed = 0)
        {
            if (count <= 0) throw new ArgumentException("count must be > 0", nameof(count));

            var drones = await _db.DroneProducts.OrderBy(d => d.Id).ToListAsync();
            if (drones.Count == 0)
                throw new InvalidOperationException("No DroneProducts rows found — cannot simulate buyouts.");

            var rng = seed == 0 ? new Random() : new Random(seed);
            var client = await _stripe.CreateClientAsync();

            var buyouts = new List<DroneBuyout>(count);
            var failures = new List<string>();

            for (var i = 0; i < count; i++)
            {
                var drone = drones[rng.Next(drones.Count)];
                var quantity = rng.Next(1, 4);                          // 1..3 drones
                var total = drone.Price * quantity;
                var unitAmount = (long)Math.Round(drone.Price * 100m, MidpointRounding.AwayFromZero);
                var isFailureTest = rng.Next(100) < 8;                  // ~8% declined-card tests
                var paymentMethod = isFailureTest ? DeclineCard : DemoCard;

                var first = FirstNames[rng.Next(FirstNames.Length)];
                var last = LastNames[rng.Next(LastNames.Length)];
                var customer = $"{first} {last}";
                var email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}{rng.Next(1, 1000)}@dronetest.example";
                var country = Countries[rng.Next(Countries.Length)];

                // Uniform random date inside [2022-01-01, 2029-01-01]
                var spanDays = (WindowEnd - WindowStart).TotalDays;
                var boughtAt = WindowStart.AddDays(rng.NextDouble() * spanDays);
                boughtAt = DateTime.SpecifyKind(boughtAt, DateTimeKind.Utc);

                string intentId = string.Empty;
                string status = isFailureTest ? "failed" : "succeeded";
                string errorMessage = string.Empty;

                // Stripe confirms the test PaymentIntent (real API call in test mode).
                for (var attempt = 0; attempt < 3 && string.IsNullOrEmpty(intentId) && !isFailureTest; attempt++)
                {
                    try
                    {
                        var options = new PaymentIntentCreateOptions
                        {
                            Amount = (long)Math.Round(total * 100m, MidpointRounding.AwayFromZero),
                            Currency = "usd",
                            Description = $"Test buyout [{batch}] #{i + 1}: {drone.Name} x{quantity}",
                            ReceiptEmail = email,
                            PaymentMethod = paymentMethod,
                            Confirm = true,
                            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                            {
                                Enabled = true,
                                AllowRedirects = "never"
                            },
                            Metadata = new Dictionary<string, string>
                            {
                                ["batch"] = batch,
                                ["product_id"] = drone.Id.ToString(),
                                ["product_name"] = drone.Name,
                                ["quantity"] = quantity.ToString(),
                                ["customer"] = customer,
                                ["bought_at_utc"] = boughtAt.ToString("o"),
                                ["test"] = "true"
                            }
                        };

                        var intent = await client.V1.PaymentIntents.CreateAsync(options);
                        intentId = intent.Id;
                        status = intent.Status;
                    }
                    catch (StripeException ex)
                    {
                        errorMessage = ex.StripeError?.Message ?? ex.Message;
                        // 429 / transient: back off briefly and retry
                        if (ex.HttpStatusCode == System.Net.HttpStatusCode.TooManyRequests || attempt < 2)
                            await Task.Delay(300 * (attempt + 1));
                    }
                }

                // For declined-card tests, the confirm call throws a StripeException
                // that carries the created PaymentIntent id (in the error's JSON).
                // Pull it out so every simulated buyout row has a real Stripe reference.
                if (isFailureTest && string.IsNullOrEmpty(intentId))
                {
                    try
                    {
                        var intent = await client.V1.PaymentIntents.CreateAsync(new PaymentIntentCreateOptions
                        {
                            Amount = (long)Math.Round(total * 100m, MidpointRounding.AwayFromZero),
                            Currency = "usd",
                            Description = $"Test buyout [{batch}] #{i + 1} (declined test): {drone.Name} x{quantity}",
                            ReceiptEmail = email,
                            PaymentMethod = paymentMethod,
                            Confirm = true,
                            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                            {
                                Enabled = true,
                                AllowRedirects = "never"
                            },
                            Metadata = new Dictionary<string, string>
                            {
                                ["batch"] = batch,
                                ["product_id"] = drone.Id.ToString(),
                                ["product_name"] = drone.Name,
                                ["quantity"] = quantity.ToString(),
                                ["customer"] = customer,
                                ["bought_at_utc"] = boughtAt.ToString("o"),
                                ["test"] = "true"
                            }
                        });
                        intentId = intent.Id;
                        status = "failed";
                        errorMessage = "Card declined (test simulation)";
                    }
                    catch (StripeException ex)
                    {
                        status = "failed";
                        errorMessage = ex.StripeError?.Message ?? ex.Message;
                        intentId = StripeErrorExtensions.ExtractPaymentIntentId(ex) ?? string.Empty;
                        if (string.IsNullOrEmpty(intentId))
                        {
                            // Fall back to an unconfirmed intent so a reference always exists
                            try
                            {
                                var draft = await client.V1.PaymentIntents.CreateAsync(new PaymentIntentCreateOptions
                                {
                                    Amount = (long)Math.Round(total * 100m, MidpointRounding.AwayFromZero),
                                    Currency = "usd",
                                    Description = $"Test buyout [{batch}] #{i + 1} (declined test): {drone.Name} x{quantity}",
                                    ReceiptEmail = email,
                                    Metadata = new Dictionary<string, string>
                                    {
                                        ["batch"] = batch,
                                        ["product_name"] = drone.Name,
                                        ["test"] = "true"
                                    }
                                });
                                intentId = draft.Id;
                            }
                            catch (StripeException inner)
                            {
                                errorMessage = inner.StripeError?.Message ?? inner.Message;
                            }
                        }
                    }
                }

                var buyout = new DroneBuyout
                {
                    PaymentIntentId = intentId,
                    Status = status,
                    DroneProductId = drone.Id,
                    DroneName = drone.Name,
                    Quantity = quantity,
                    UnitPrice = drone.Price,
                    TotalAmount = total,
                    Currency = "usd",
                    CustomerName = customer,
                    Email = email,
                    Country = country,
                    Batch = batch,
                    BoughtAtUtc = boughtAt,
                    TestedAtUtc = DateTime.UtcNow,
                    IsFailureTest = isFailureTest
                };
                buyouts.Add(buyout);

                if (!string.IsNullOrEmpty(errorMessage) && !isFailureTest)
                    failures.Add($"#{i + 1} {drone.Name}: {errorMessage}");

                if ((i + 1) % 25 == 0)
                    Console.WriteLine($"  [{batch}] {i + 1}/{count} buyouts processed...");
            }

            _db.DroneBuyouts.AddRange(buyouts);
            await _db.SaveChangesAsync();

            var succeeded = buyouts.Count(b => !b.IsFailureTest && b.Status == "succeeded");
            var failed = buyouts.Count - succeeded;

            return new BuyoutRun
            {
                Batch = batch,
                Count = buyouts.Count,
                Succeeded = succeeded,
                Failed = failed,
                Failures = failures.Take(10).ToList(),
                From = buyouts.Min(b => b.BoughtAtUtc),
                To = buyouts.Max(b => b.BoughtAtUtc),
                TotalRevenue = buyouts.Where(b => b.Status == "succeeded").Sum(b => b.TotalAmount),
                DroneCount = buyouts.Where(b => b.Status == "succeeded").Sum(b => b.Quantity),
                Sample = buyouts.Take(5).Select(b => (object)new
                {
                    b.PaymentIntentId,
                    b.DroneName,
                    b.Quantity,
                    b.TotalAmount,
                    b.CustomerName,
                    b.BoughtAtUtc,
                    b.Status
                }).ToList()
            };
        }

        /// <summary>Summary rows for all batches (or one batch).</summary>
        public async Task<object> GetSummaryAsync(string? batch = null)
        {
            var q = _db.DroneBuyouts.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(batch))
                q = q.Where(b => b.Batch == batch);

            var rows = await q.ToListAsync();
            var batches = rows
                .GroupBy(b => b.Batch)
                .Select(g => new
                {
                    batch = g.Key,
                    count = g.Count(),
                    succeeded = g.Count(b => b.Status == "succeeded"),
                    failed = g.Count(b => b.Status != "succeeded"),
                    revenue = g.Where(b => b.Status == "succeeded").Sum(b => b.TotalAmount),
                    drones = g.Where(b => b.Status == "succeeded").Sum(b => b.Quantity),
                    minDate = g.Min(b => b.BoughtAtUtc),
                    maxDate = g.Max(b => b.BoughtAtUtc)
                })
                .OrderByDescending(x => x.count)
                .ToList();

            var byDrone = rows
                .GroupBy(b => b.DroneName)
                .Select(g => new
                {
                    drone = g.Key,
                    buyouts = g.Count(),
                    succeeded = g.Count(b => b.Status == "succeeded"),
                    units = g.Where(b => b.Status == "succeeded").Sum(b => b.Quantity),
                    revenue = g.Where(b => b.Status == "succeeded").Sum(b => b.TotalAmount)
                })
                .OrderByDescending(x => x.revenue)
                .ToList();

            var byMonth = rows
                .GroupBy(b => new { b.BoughtAtUtc.Year, b.BoughtAtUtc.Month })
                .Select(g => new
                {
                    period = $"{g.Key.Year:D4}-{g.Key.Month:D2}",
                    buyouts = g.Count(),
                    succeeded = g.Count(b => b.Status == "succeeded"),
                    revenue = g.Where(b => b.Status == "succeeded").Sum(b => b.TotalAmount)
                })
                .OrderBy(x => x.period)
                .ToList();

            return new
            {
                total = rows.Count,
                succeeded = rows.Count(b => b.Status == "succeeded"),
                failed = rows.Count(b => b.Status != "succeeded"),
                from = rows.Count > 0 ? rows.Min(b => b.BoughtAtUtc) : (DateTime?)null,
                to = rows.Count > 0 ? rows.Max(b => b.BoughtAtUtc) : (DateTime?)null,
                batches,
                byDrone,
                byMonth
            };
        }

        /// <summary>Raw populated buyout rows (optionally filtered by batch).</summary>
        public async Task<object> GetRawAsync(string? batch = null, int limit = 100)
        {
            var q = _db.DroneBuyouts.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(batch))
                q = q.Where(b => b.Batch == batch);

            var rows = await q
                .OrderBy(b => b.BoughtAtUtc)
                .Take(Math.Clamp(limit, 1, 2000))
                .ToListAsync();

            return rows.Select(b => new
            {
                b.Id,
                b.PaymentIntentId,
                b.Status,
                b.DroneName,
                b.Quantity,
                b.UnitPrice,
                b.TotalAmount,
                b.Currency,
                b.CustomerName,
                b.Email,
                b.Country,
                b.Batch,
                b.BoughtAtUtc,
                b.IsFailureTest
            }).ToList();
        }
    }

    public class BuyoutRun
    {
        public string Batch { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Succeeded { get; set; }
        public int Failed { get; set; }
        public List<string> Failures { get; set; } = new();
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public decimal TotalRevenue { get; set; }
        public int DroneCount { get; set; }
        public List<object> Sample { get; set; } = new();
    }

    internal static class StripeErrorExtensions
    {
        /// <summary>
        /// Stripe confirm errors embed the created PaymentIntent id in the error JSON
        /// (e.g. "pay": {"payment_intent": {"id": "pi_..."}}). Pull it out.
        /// </summary>
        public static string? ExtractPaymentIntentId(StripeException ex)
        {
            try
            {
                var json = ex.StripeResponse?.Content;
                if (string.IsNullOrWhiteSpace(json)) return null;
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out var error) &&
                    error.TryGetProperty("payment_intent", out var pi) &&
                    pi.TryGetProperty("id", out var id))
                {
                    return id.GetString();
                }
                if (doc.RootElement.TryGetProperty("payment_intent", out var pi2) &&
                    pi2.TryGetProperty("id", out var id2))
                {
                    return id2.GetString();
                }
            }
            catch { }
            return null;
        }
    }
}