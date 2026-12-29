using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DroneProductsApi.Models
{
    /// <summary>
    /// Detailed product specifications stored in its own table (ProductSpecifications)
    /// inside DroneProducts.db, related to DroneProduct via foreign key.
    /// </summary>
    public class ProductSpecifications
    {
        [Key]
        public int Id { get; set; }

        // ── Foreign Key relation ─────────────────────────────
        [Required]
        public int DroneProductId { get; set; }

        [ForeignKey(nameof(DroneProductId))]
        public virtual DroneProduct? DroneProduct { get; set; }

        // ── Sensor & Camera ──────────────────────────────────
        [MaxLength(100)]
        public string Sensor { get; set; } = string.Empty;

        [MaxLength(50)]
        public string PhotoResolution { get; set; } = string.Empty;

        [MaxLength(100)]
        public string VideoResolution { get; set; } = string.Empty;

        [MaxLength(50)]
        public string GimbalType { get; set; } = string.Empty;

        // ── Transmission ─────────────────────────────────────
        [MaxLength(100)]
        public string TransmissionSystem { get; set; } = string.Empty;

        [MaxLength(50)]
        public string MaxTransmissionRange { get; set; } = string.Empty;

        [MaxLength(50)]
        public string LiveViewQuality { get; set; } = string.Empty;

        // ── Flight ───────────────────────────────────────────
        [MaxLength(50)]
        public string MaxFlightTime { get; set; } = string.Empty;

        [MaxLength(50)]
        public string MaxSpeed { get; set; } = string.Empty;

        [MaxLength(50)]
        public string MaxWindResistance { get; set; } = string.Empty;

        // ── Safety & Sensing ─────────────────────────────────
        [MaxLength(100)]
        public string ObstacleSensing { get; set; } = string.Empty;

        [MaxLength(100)]
        public string GNSS { get; set; } = string.Empty;

        // ── Physical ─────────────────────────────────────────
        [MaxLength(50)]
        public string Weight { get; set; } = string.Empty;

        [MaxLength(100)]
        public string OperatingTemperature { get; set; } = string.Empty;

        // ── Misc ─────────────────────────────────────────────
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Camera-related specification sub-table, related to ProductSpecifications (1:1..n)
    /// </summary>
    public class SpecificationCamera
    {
        [Key]
        public int Id { get; set; }

        public int ProductSpecificationsId { get; set; }

        [ForeignKey(nameof(ProductSpecificationsId))]
        public virtual ProductSpecifications? ProductSpecifications { get; set; }

        [MaxLength(100)]
        public string SensorType { get; set; } = string.Empty;

        [MaxLength(50)]
        public string EffectivePixels { get; set; } = string.Empty;

        [MaxLength(100)]
        public string LensFOV { get; set; } = string.Empty;

        [MaxLength(100)]
        public string IsoRange { get; set; } = string.Empty;

        [MaxLength(100)]
        public string PhotoFormats { get; set; } = string.Empty;

        [MaxLength(100)]
        public string VideoFormats { get; set; } = string.Empty;

        [MaxLength(50)]
        public string SupportedSDCards { get; set; } = string.Empty;
    }

    /// <summary>
    /// Battery-related specification sub-table, related to ProductSpecifications (1:1..n)
    /// </summary>
    public class SpecificationBattery
    {
        [Key]
        public int Id { get; set; }

        public int ProductSpecificationsId { get; set; }

        [ForeignKey(nameof(ProductSpecificationsId))]
        public virtual ProductSpecifications? ProductSpecifications { get; set; }

        [MaxLength(100)]
        public string BatteryType { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Capacity { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Voltage { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ChargingTime { get; set; } = string.Empty;

        [MaxLength(50)]
        public string MaxFlightTime { get; set; } = string.Empty;

        [MaxLength(50)]
        public string OperatingTemp { get; set; } = string.Empty;
    }
}
