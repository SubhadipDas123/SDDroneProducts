using System.ComponentModel.DataAnnotations;

namespace DroneProductsApi.Models
{
    public class DroneProduct
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }
        
        public string Description { get; set; } = string.Empty;
        
        public string ImageUrl { get; set; } = string.Empty;
        
        public bool IsAvailable { get; set; } = true;

        // Technical Specifications
        public string FlightTime { get; set; } = "30 minutes";
        public string MaxSpeed { get; set; } = "65 km/h";
        public string CameraResolution { get; set; } = "4K Ultra HD";
        public string Range { get; set; } = "10 km";
        public string Weight { get; set; } = "899g";
        public string Battery { get; set; } = "3500mAh LiPo";
        public string GPS { get; set; } = "Dual GPS/GLONASS";
        public string ObstacleAvoidance { get; set; } = "360° sensors";
        
        // Camera Features
        public bool HasVideoRecording { get; set; } = true;
        public bool HasHDRSupport { get; set; } = true;
        public bool HasGimbal { get; set; } = true;
        public bool HasSlowMotion { get; set; } = true;
        public string PhotoResolution { get; set; } = "20MP";
        
        // Safety Features
        public bool HasReturnToHome { get; set; } = true;
        public bool HasLowBatteryAlert { get; set; } = true;
        public bool HasGeofencing { get; set; } = true;
        public bool HasEmergencyLanding { get; set; } = true;
        public bool HasWindResistance { get; set; } = true;
        
        // Smart Features
        public bool HasActiveTrack { get; set; } = true;
        public bool HasQuickShots { get; set; } = true;
        public bool HasHyperlapse { get; set; } = true;
        public bool HasPanoramaMode { get; set; } = true;
        public bool HasFPVMode { get; set; } = true;

        // Extra product fields used by the CRUD views
        public string Category { get; set; } = "Drones";
        public string Brand { get; set; } = "Generic";
        public int StockQuantity { get; set; } = 10;
    }
}