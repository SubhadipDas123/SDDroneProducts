using Microsoft.AspNetCore.Mvc;
using DroneProductsApi.Models;
using DroneProductsApi.Services;
using Stripe;

namespace DroneProductsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApiPaymentController : ControllerBase
    {
        private readonly StripePaymentService _stripe;
        private readonly IConfiguration _configuration;

        public ApiPaymentController(StripePaymentService stripe, IConfiguration configuration)
        {
            _stripe = stripe;
            _configuration = configuration;
        }

        // GET api/ApiPayment/stripe/publishable-key
        // Returns the public Stripe publishable key (safe to expose to browsers).
        [HttpGet("stripe/publishable-key")]
        public IActionResult GetPublishableKey()
        {
            var key = _configuration["Stripe:PublishableKey"] ?? string.Empty;
            key = System.Text.RegularExpressions.Regex.Replace(key,
                @"\$\{([A-Za-z0-9_]+)\}",
                m => Environment.GetEnvironmentVariable(m.Groups[1].Value) ?? string.Empty);
            if (key.StartsWith("${")) key = string.Empty;
            return Ok(new { publishableKey = key });
        }

        // GET api/payment/stripe/check-connection
        // Verifies the connection to Stripe by fetching the account balance.
        [HttpGet("stripe/check-connection")]
        public async Task<IActionResult> CheckStripeConnection()
        {
            try
            {
                return Ok(await _stripe.CheckConnectionAsync());
            }
            catch (StripeException ex)
            {
                return BadRequest(new { connected = false, error = ex.Message, stripeError = ex.StripeError?.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { connected = false, error = ex.Message });
            }
        }

        // POST api/payment/stripe/demo-drone
        // Runs a test-mode payment for a sample drone (e.g. ?droneName=DJI%20Mini%203%20Pro).
        [HttpPost("stripe/demo-drone")]
        public async Task<IActionResult> DemoDronePayment([FromQuery] string? droneName = null)
        {
            try
            {
                return Ok(await _stripe.CreateDemoDronePaymentAsync(droneName));
            }
            catch (StripeException ex)
            {
                return BadRequest(new { success = false, error = ex.Message, stripeError = ex.StripeError?.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // POST api/ApiPayment/create-session
        // Creates a real Stripe Checkout Session and returns its hosted payment URL.
        [HttpPost("create-session")]
        public async Task<IActionResult> CreateSession(
            [FromBody] PaymentRequest request,
            [FromQuery] string? stripeGatewayId = null)
        {
            if (request == null)
            {
                return BadRequest(new { error = "Invalid request" });
            }

            try
            {
                // Public origin for Stripe success/cancel redirects. Behind the
                // Hostinger Node proxy the request host is the internal API
                // target, so prefer X-Forwarded-* and the configured Urls:Api.
                var configured = _configuration["Urls:Api"];
                var forwardedHost = Request.Headers["X-Forwarded-Host"].FirstOrDefault();
                var forwardedProto = Request.Headers["X-Forwarded-Proto"].FirstOrDefault();

                string baseUrl;
                if (!string.IsNullOrWhiteSpace(forwardedHost))
                {
                    baseUrl = $"{forwardedProto ?? Request.Scheme}://{forwardedHost}";
                }
                else if (!string.IsNullOrWhiteSpace(configured))
                {
                    baseUrl = configured!;
                }
                else
                {
                    baseUrl = $"{Request.Scheme}://{Request.Host}";
                }

                return Ok(await _stripe.CreateCheckoutSessionAsync(request, baseUrl, stripeGatewayId));
            }
            catch (StripeException ex)
            {
                return BadRequest(new { error = ex.Message, stripeError = ex.StripeError?.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
