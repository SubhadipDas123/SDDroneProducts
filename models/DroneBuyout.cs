using System;
using System.ComponentModel.DataAnnotations;

namespace DroneProductsApi.Models
{
    /// <summary>
    /// A single random test buyout of a sample drone, populated by the
    /// test-buyout simulator (random drone, quantity, customer and date
    /// between 2022-01-01 and 2029-01-01).
    /// </summary>
    public class DroneBuyout
    {
        public int Id { get; set; }

        /// <summary>Stripe test PaymentIntent id (pi_...).</summary>
        public string PaymentIntentId { get; set; } = string.Empty;

        /// <summary>Payment status returned by Stripe test mode (succeeded / failed).</summary>
        public string Status { get; set; } = "succeeded";

        public int DroneProductId { get; set; }
        public string DroneName { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "usd";

        public string CustomerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;

        /// <summary>Test batch label (e.g. "run-1") so multiple runs can be compared.</summary>
        public string Batch { get; set; } = string.Empty;

        /// <summary>Simulated buyout date inside the 2022-01-01 .. 2029-01-01 window.</summary>
        public DateTime BoughtAtUtc { get; set; }

        public DateTime TestedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>True when the test intentionally used a declined card.</summary>
        public bool IsFailureTest { get; set; }
    }
}