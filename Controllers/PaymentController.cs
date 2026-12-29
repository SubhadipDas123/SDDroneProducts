using Microsoft.AspNetCore.Mvc;
using DroneProductsApi.Models;
using System.Linq;

namespace DroneProductsApi.Controllers
{
    public class PaymentController : Controller
    {
        // Live Stripe Payment Link for the "Drone Product" ($9.99 EUR test item).
        // The legacy gateway id pmc_1Tmc9V04qGaW5eU07WptnNge now returns HTTP 403
        // from Stripe, so the working payment link is used instead.
        public const string StripePaymentLinkUrl = "https://buy.stripe.com/test_9B628jbmjgEEcD53qS8ww00";
        public const string StripePaymentLinkId = "plink_1Tmcc404qGaW5eU0VRPnGabC";

        public IActionResult Index(decimal? amount, string? productName)
        {
            var model = new PaymentRequest
            {
                Amount = (long)(amount ?? 999.99m),
                ProductName = productName ?? "Professional Drone",
                CustomerName = "Adidas_07",
                Email = "subhadipdas2025@outlook.com",
                Address = "Sai Datta Enclave,Bangalore"
            };
            return View(model);
        }

        [HttpPost]
        public IActionResult ProcessPayment(PaymentRequest request, string stripeGatewayId)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", request);
            }

            // Redirect the user to the hosted Stripe Checkout for the configured
            // Payment Link. Custom amounts cannot be appended to a Payment Link —
            // the link itself carries the product/price.
            var redirectUrl = StripePaymentLinkUrl;

            return Redirect(redirectUrl);
        }

        // GET /DroneProducts/Stripe_Payment?productName=&quantity=&unitPrice=&customerName=&email=&phone=&street=&city=&state=&zip=
        // Called by the Drone Order Form (wwwroot/OrderForm.html). Builds the
        // PaymentRequest the Stripe_Payment.cshtml view renders.
        [HttpGet("~/DroneProducts/Stripe_Payment")]
        public IActionResult Stripe_Payment(
            string? productName, int? quantity, decimal? unitPrice,
            string? customerName, string? email, string? phone,
            string? street, string? city, string? state, string? zip,
            string? notes)
        {
            var qty = Math.Max(1, quantity ?? 1);
            var price = unitPrice ?? 999.99m;

            var addressParts = new[] { street, city, state, zip }
                .Where(p => !string.IsNullOrWhiteSpace(p));
            var fullAddress = string.Join(", ", addressParts);

            var model = new PaymentRequest
            {
                ProductName = string.IsNullOrWhiteSpace(productName) ? "Professional Drone" : productName!,
                Amount = (long)Math.Round(price * qty, 2),
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Guest Customer" : customerName!,
                Email = string.IsNullOrWhiteSpace(email) ? "subhadipdas2025@outlook.com" : email!,
                Address = string.IsNullOrWhiteSpace(fullAddress) ? "Sai Datta Enclave,Bangalore" : fullAddress
            };

            // Pass the extra order details through to the view
            ViewBag.Quantity = qty;
            ViewBag.UnitPrice = price;
            ViewBag.Phone = phone ?? string.Empty;
            ViewBag.Notes = notes ?? string.Empty;

            return View("Stripe_Payment", model);
        }

        public IActionResult Success(string? session_id = null, string? payment_intent = null)
        {
            ViewBag.SessionId = session_id;
            ViewBag.PaymentIntentId = payment_intent;
            return View();
        }

        // GET /DroneProducts/Success?session_id={CHECKOUT_SESSION_ID}
        // Stripe Checkout redirect target after a successful test payment.
        [HttpGet("~/DroneProducts/Success")]
        public IActionResult SuccessPage(string? session_id = null, string? payment_intent = null)
        {
            ViewBag.SessionId = session_id;
            ViewBag.PaymentIntentId = payment_intent;
            return View("Success");
        }

        // GET /DroneProducts/Cancel
        // Stripe Checkout redirect target when the shopper abandons payment.
        [HttpGet("~/DroneProducts/Cancel")]
        public IActionResult CancelPage()
        {
            return View("Cancel");
        }

        public IActionResult Cancel()
        {
            return View();
        }
    }
}