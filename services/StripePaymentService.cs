using DroneProductsApi.Data;
using DroneProductsApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DroneProductsApi.Services
{
    /// <summary>
    /// Stripe integration service used to verify connectivity and run a
    /// test-mode demo purchase of a sample drone.
    /// </summary>
    public class StripePaymentService
    {
        private readonly IConfiguration _configuration;
        private readonly DroneDbContext _db;

        public StripePaymentService(IConfiguration configuration, DroneDbContext db)
        {
            _configuration = configuration;
            _db = db;
        }

        /// <summary>
        /// Resolves the Stripe secret key from configuration
        /// (Stripe:SecretKey, falling back to the STRIPE_SECRET_KEY env var and
        /// the seeded PaymentApiKeys table). Placeholder values like
        /// "${STRIPE_SECRET_KEY}" are expanded from the environment.
        /// </summary>
        private async Task<string> ResolveSecretKeyAsync()
        {
            var configured = _configuration["Stripe:SecretKey"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                // Expand ${NAME} placeholders from the environment.
                configured = System.Text.RegularExpressions.Regex.Replace(configured,
                    @"\$\{([A-Za-z0-9_]+)\}",
                    m => Environment.GetEnvironmentVariable(m.Groups[1].Value) ?? string.Empty);

                if (!string.IsNullOrWhiteSpace(configured) &&
                    !configured.Contains("...") &&
                    !configured.StartsWith("${"))
                {
                    return configured;
                }
            }

            var fromEnv = Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
            if (!string.IsNullOrWhiteSpace(fromEnv) && !fromEnv.StartsWith("${"))
            {
                return fromEnv;
            }

            var seeded = await _db.PaymentApiKeys
                .FirstOrDefaultAsync(k => k.Key == "StripeSecretKey");
            if (!string.IsNullOrWhiteSpace(seeded?.Value) && !seeded.Value.StartsWith("${"))
            {
                return seeded.Value;
            }

            throw new InvalidOperationException(
                "Stripe secret key is not configured. Set STRIPE_SECRET_KEY in the environment / .env.");
        }

        public async Task<StripeClient> CreateClientAsync()
        {
            return new StripeClient(await ResolveSecretKeyAsync());
        }

        /// <summary>
        /// Checks the connection to Stripe by retrieving the account balance.
        /// </summary>
        public async Task<object> CheckConnectionAsync()
        {
            var client = await CreateClientAsync();
            var balance = await client.V1.Balance.GetAsync();

            return new
            {
                connected = true,
                livemode = balance.Livemode,
                available = balance.Available?.Select(b => new { amount = b.Amount / 100m, currency = b.Currency }),
                pending = balance.Pending?.Select(b => new { amount = b.Amount / 100m, currency = b.Currency })
            };
        }

        /// <summary>
        /// Creates a Stripe Checkout Session for the order placed on the OrderForm page.
        /// The returned URL is the hosted Stripe payment page (test mode when the
        /// configured key is a test key).
        /// </summary>
        public async Task<object> CreateCheckoutSessionAsync(
            PaymentRequest request,
            string? baseUrl = null,
            string? stripeGatewayId = null)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var amount = request.Amount > 0 ? request.Amount : 0m;
            var productName = string.IsNullOrWhiteSpace(request.ProductName)
                ? "Professional Drone"
                : request.ProductName.Trim();
            var quantity = 1;

            // The order form sends the total (unit price x quantity); when Amount
            // carries the full total, charge it as a single line item.
            var unitAmount = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
            if (unitAmount <= 0)
            {
                throw new InvalidOperationException("Order amount must be greater than zero.");
            }

            var client = await CreateClientAsync();
            var origin = (baseUrl ?? "http://localhost:5570").TrimEnd('/');
            var sessionIdPlaceholder = "{CHECKOUT_SESSION_ID}";

            var options = new Stripe.Checkout.SessionCreateOptions
            {
                Mode = "payment",
                SuccessUrl = $"{origin}/DroneProducts/Success?session_id={sessionIdPlaceholder}",
                CancelUrl = $"{origin}/DroneProducts/Cancel",
                CustomerEmail = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email,
                LineItems = new List<Stripe.Checkout.SessionLineItemOptions>
                {
                    new Stripe.Checkout.SessionLineItemOptions
                    {
                        Quantity = quantity,
                        PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                        {
                            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "usd" : request.Currency.ToLowerInvariant(),
                            UnitAmount = unitAmount,
                            ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                            {
                                Name = productName,
                                Description = string.IsNullOrWhiteSpace(request.Description)
                                    ? $"Drone order: {productName}"
                                    : request.Description
                            }
                        }
                    }
                },
                Metadata = new Dictionary<string, string>
                {
                    ["product_name"] = productName,
                    ["customer_name"] = request.CustomerName ?? string.Empty,
                    ["address"] = request.Address ?? string.Empty,
                    ["stripe_gateway_id"] = stripeGatewayId ?? string.Empty
                }
            };

            var session = await client.V1.Checkout.Sessions.CreateAsync(options);

            return new
            {
                sessionId = session.Id,
                redirectUrl = session.Url,
                status = session.Status,
                amount = session.AmountTotal / 100m,
                currency = session.Currency,
                productName = productName,
                livemode = session.Livemode
            };
        }

        /// <summary>
        /// Creates and confirms a test-mode PaymentIntent for buying a sample drone
        /// using Stripe's test payment method <c>pm_card_visa</c>.
        /// </summary>
        public async Task<object> CreateDemoDronePaymentAsync(string? droneName = null)
        {
            // Pick the requested drone, otherwise the first available sample drone.
            var drone = await _db.DroneProducts
                .Where(d => droneName == null ? d.IsAvailable : d.Name == droneName)
                .OrderBy(d => d.Id)
                .FirstOrDefaultAsync()
                ?? await _db.DroneProducts.OrderBy(d => d.Id).FirstOrDefaultAsync();

            if (drone == null)
            {
                throw new InvalidOperationException("No drone products found to purchase.");
            }

            var client = await CreateClientAsync();
            var amountInCents = (long)Math.Round(drone.Price * 100m, MidpointRounding.AwayFromZero);

            var options = new PaymentIntentCreateOptions
            {
                Amount = amountInCents,
                Currency = "usd",
                Description = $"Demo purchase: {drone.Name}",
                ReceiptEmail = "demo@droneproducts.example",
                PaymentMethod = "pm_card_visa",
                Confirm = true,
                AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
                {
                    Enabled = true,
                    AllowRedirects = "never"
                },
                Metadata = new Dictionary<string, string>
                {
                    ["product_id"] = drone.Id.ToString(),
                    ["product_name"] = drone.Name,
                    ["demo"] = "true"
                }
            };

            var intent = await client.V1.PaymentIntents.CreateAsync(options);

            return new
            {
                connected = true,
                success = intent.Status == "succeeded",
                paymentIntentId = intent.Id,
                status = intent.Status,
                amount = intent.Amount / 100m,
                currency = intent.Currency,
                product = new { id = drone.Id, name = drone.Name, price = drone.Price },
                description = intent.Description,
                livemode = intent.Livemode
            };
        }
    }
}
