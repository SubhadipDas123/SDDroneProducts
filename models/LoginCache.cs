using System;
using System.ComponentModel.DataAnnotations;

namespace DroneProductsApi.Models
{
    /// <summary>
    /// Cached login credentials captured from the OrderForm / Create New Drone page.
    /// Stored in DroneProducts.db under the LoginCaches table.
    /// </summary>
    public class LoginCache
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string Password { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Quantity { get; set; } = string.Empty;
        public string TotalAmount { get; set; } = string.Empty;

        /// <summary>Where the credentials were captured (e.g. "OrderForm", "CreateNewDrone").</summary>
        public string Source { get; set; } = "OrderForm";

        public DateTime CachedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
