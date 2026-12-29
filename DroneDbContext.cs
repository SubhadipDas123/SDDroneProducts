using DroneProductsApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DroneProductsApi.Data
{
    public class DroneDbContext : DbContext
    {
        

        public DroneDbContext(DbContextOptions<DroneDbContext> options) : base(options)
        {
        }

        public DbSet<DroneProduct> DroneProducts { get; set; }

        /// <summary>
        /// API key / value pairs used by payment integrations (e.g. Stripe, PayPal).
        /// </summary>
        public DbSet<PaymentApiKey> PaymentApiKeys { get; set; }

        /// <summary>
        /// Detailed per-product specifications with related camera & battery sub-tables.
        /// </summary>
        public DbSet<ProductSpecifications> ProductSpecifications { get; set; }
        public DbSet<SpecificationCamera> SpecificationCameras { get; set; }
        public DbSet<SpecificationBattery> SpecificationBatteries { get; set; }

        /// <summary>
        /// Cached login credentials captured from the OrderForm / Create New Drone page.
        /// </summary>
        public DbSet<LoginCache> LoginCaches { get; set; }

        /// <summary>
        /// Random test buyouts of sample drones (2022-01-01 .. 2029-01-01).
        /// </summary>
        public DbSet<DroneBuyout> DroneBuyouts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DroneProduct>()
                .Property(p => p.Price)
                .HasColumnType("decimal(18,2)");

            // Payment API keys (key / value pairs)
            modelBuilder.Entity<PaymentApiKey>(entity =>
            {
                entity.Property(k => k.Key).IsRequired().HasMaxLength(100);
                entity.Property(k => k.Value).IsRequired();
                entity.HasIndex(k => k.Key).IsUnique();
            });

            // ── Relations: DroneProduct 1──1..n ProductSpecifications ──1..n Camera/Battery ──
            modelBuilder.Entity<ProductSpecifications>()
                .HasOne(s => s.DroneProduct)
                .WithMany()
                .HasForeignKey(s => s.DroneProductId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SpecificationCamera>()
                .HasOne(c => c.ProductSpecifications)
                .WithMany()
                .HasForeignKey(c => c.ProductSpecificationsId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SpecificationBattery>()
                .HasOne(b => b.ProductSpecifications)
                .WithMany()
                .HasForeignKey(b => b.ProductSpecificationsId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index for fast FK lookups
            modelBuilder.Entity<ProductSpecifications>()
                .HasIndex(s => s.DroneProductId);

            // Login cache: fast lookup by email
            modelBuilder.Entity<LoginCache>(entity =>
            {
                entity.Property(l => l.Email).IsRequired().HasMaxLength(150);
                entity.Property(l => l.Password).IsRequired().HasMaxLength(256);
                entity.HasIndex(l => l.Email);
            });

            modelBuilder.Entity<DroneBuyout>(entity =>
            {
                entity.Property(b => b.UnitPrice).HasColumnType("decimal(18,2)");
                entity.Property(b => b.TotalAmount).HasColumnType("decimal(18,2)");
                entity.Property(b => b.PaymentIntentId).HasMaxLength(200);
                entity.Property(b => b.Batch).HasMaxLength(50);
                entity.HasIndex(b => b.Batch);
                entity.HasIndex(b => b.BoughtAtUtc);
            });

            modelBuilder.Entity<PaymentApiKey>().HasData(
                new PaymentApiKey { Id = 1, Key = "StripePublishableKey", Value = "${STRIPE_PUBLISHABLE_KEY}" },
                new PaymentApiKey { Id = 2, Key = "StripeSecretKey", Value = "${STRIPE_SECRET_KEY}" }
            );

            // Seed data (aligned with DroneProduct.cs)
            modelBuilder.Entity<DroneProduct>().HasData(
                new DroneProduct
                {
                    Id = 1,
                    Name = "DJI Mini 3 Pro",
                    Description = "Ultra-compact drone with 4K HDR camera and obstacle avoidance",
                    Price = 759.00m,
                    ImageUrl = "/css/Drone_1.jpeg",
                    IsAvailable = true,
                    FlightTime = "34 minutes",
                    MaxSpeed = "57.6 km/h",
                    CameraResolution = "4K/60fps HDR",
                    Range = "12 km",
                    Weight = "249g",
                    PhotoResolution = "48MP",
                    HasActiveTrack = true,
                    HasQuickShots = true,
                    HasHyperlapse = true
                },
                new DroneProduct
                {
                    Id = 2,
                    Name = "DJI Air 2S",
                    Description = "Professional drone with 1-inch CMOS sensor and MasterShots",
                    Price = 999.00m,
                    ImageUrl = "/css/Drone_2.jpeg",
                    IsAvailable = true,
                    FlightTime = "31 minutes",
                    MaxSpeed = "68.4 km/h",
                    CameraResolution = "5.4K/30fps",
                    Range = "12 km",
                    Weight = "595g",
                    PhotoResolution = "20MP",
                    GPS = "Dual GPS/GLONASS",
                    ObstacleAvoidance = "Forward, Backward, Downward Sensors",
                    HasActiveTrack = true,
                    HasFPVMode = true
                },
                new DroneProduct
                {
                    Id = 3,
                    Name = "DJI Mavic 3 Classic",
                    Description = "Flagship drone with Hasselblad camera and 46-minute flight time",
                    Price = 1599.00m,
                    ImageUrl = "/css/Drone_3.jpeg",
                    IsAvailable = true,
                    FlightTime = "46 minutes",
                    MaxSpeed = "75.6 km/h",
                    CameraResolution = "5.1K/50fps",
                    Range = "15 km",
                    Weight = "895g",
                    PhotoResolution = "20MP",
                    HasActiveTrack = true,
                    HasHyperlapse = true,
                    HasPanoramaMode = true
                },
                new DroneProduct
                {
                    Id = 4,
                    Name = "DJI FPV Racing Drone",
                    Description = "High-speed FPV drone with immersive flight experience",
                    Price = 1299.00m,
                    ImageUrl = "/css/Drone_4.jpeg",
                    IsAvailable = true,
                    FlightTime = "20 minutes",
                    MaxSpeed = "140 km/h",
                    CameraResolution = "4K/60fps",
                    Range = "10 km",
                    Weight = "795g",
                    PhotoResolution = "12MP",
                    HasFPVMode = true,
                    HasEmergencyLanding = true,
                    HasWindResistance = true
                },
                new DroneProduct
                {
                    Id = 5,
                    Name = "DJI Mini SE",
                    Description = "Entry-level drone perfect for beginners with 2.7K camera",
                    Price = 299.00m,
                    ImageUrl = "/css/Drone_5.jpeg",
                    IsAvailable = true,
                    FlightTime = "30 minutes",
                    MaxSpeed = "46.8 km/h",
                    CameraResolution = "2.7K/30fps",
                    Range = "4 km",
                    Weight = "249g",
                    PhotoResolution = "12MP",
                    HasReturnToHome = true,
                    HasQuickShots = true
                },
                new DroneProduct
                {
                    Id = 6,
                    Name = "DJI Inspire 3",
                    Description = "Professional cinema drone with full-frame camera and dual operator support",
                    Price = 16499.00m,
                    ImageUrl = "/css/Drone_6.jpeg",
                    IsAvailable = false,
                    FlightTime = "28 minutes",
                    MaxSpeed = "94 km/h",
                    CameraResolution = "8K/75fps",
                    Range = "15 km",
                    Weight = "4280g",
                    PhotoResolution = "24MP",
                    HasActiveTrack = true,
                    HasHyperlapse = true,
                    HasPanoramaMode = true,
                    HasFPVMode = true
                }
            );

            // ── Seed ProductSpecifications (1 row per drone, FK -> DroneProducts) ──
            modelBuilder.Entity<ProductSpecifications>().HasData(
                new ProductSpecifications
                {
                    Id = 1, DroneProductId = 1,
                    Sensor = "1/1.3-inch CMOS", PhotoResolution = "48MP", VideoResolution = "4K/60fps HDR",
                    GimbalType = "3-axis mechanical", TransmissionSystem = "DJI O3",
                    MaxTransmissionRange = "12 km (FCC)", LiveViewQuality = "1080p/30fps",
                    MaxFlightTime = "34 min (47 min with Plus battery)", MaxSpeed = "57.6 km/h",
                    MaxWindResistance = "Level 5", ObstacleSensing = "Tri-directional",
                    GNSS = "GPS + GLONASS + Galileo", Weight = "<249g",
                    OperatingTemperature = "-10°C to 40°C",
                    Description = "Ultra-lightweight design under 249 grams, tri-directional obstacle sensing and true vertical shooting."
                },
                new ProductSpecifications
                {
                    Id = 2, DroneProductId = 2,
                    Sensor = "1-inch CMOS", PhotoResolution = "20MP", VideoResolution = "5.4K/30fps, 4K/60fps",
                    GimbalType = "3-axis mechanical", TransmissionSystem = "OcuSync 3.0 (O3)",
                    MaxTransmissionRange = "12 km (FCC)", LiveViewQuality = "1080p/30fps",
                    MaxFlightTime = "31 min", MaxSpeed = "68.4 km/h",
                    MaxWindResistance = "Level 5", ObstacleSensing = "4-directional (APAS 4.0)",
                    GNSS = "GPS + GLONASS + Galileo", Weight = "595g",
                    OperatingTemperature = "-10°C to 40°C",
                    Description = "Mid-sized drone with 1-inch CMOS sensor and MasterShots."
                },
                new ProductSpecifications
                {
                    Id = 3, DroneProductId = 3,
                    Sensor = "4/3 CMOS Hasselblad", PhotoResolution = "20MP", VideoResolution = "5.1K/50fps, 4K/120fps",
                    GimbalType = "3-axis mechanical", TransmissionSystem = "DJI O3+",
                    MaxTransmissionRange = "15 km (FCC)", LiveViewQuality = "1080p/60fps",
                    MaxFlightTime = "46 min", MaxSpeed = "75.6 km/h",
                    MaxWindResistance = "Level 5", ObstacleSensing = "Omnidirectional",
                    GNSS = "GPS + GLONASS + Galileo", Weight = "895g",
                    OperatingTemperature = "-10°C to 40°C",
                    Description = "Professional Hasselblad camera with omnidirectional vision sensing."
                },
                new ProductSpecifications
                {
                    Id = 4, DroneProductId = 4,
                    Sensor = "1/2.3-inch CMOS (150° FOV)", PhotoResolution = "12MP", VideoResolution = "4K/60fps",
                    GimbalType = "Single-axis", TransmissionSystem = "DJI O3",
                    MaxTransmissionRange = "10 km (FCC)", LiveViewQuality = "810p/120fps (≤28 ms latency)",
                    MaxFlightTime = "20 min", MaxSpeed = "140 km/h",
                    MaxWindResistance = "Level 7", ObstacleSensing = "Forward / Downward",
                    GNSS = "GPS + GLONASS + Galileo", Weight = "795g",
                    OperatingTemperature = "-10°C to 40°C",
                    Description = "High-speed FPV platform, 0-100 km/h in 2 seconds, dedicated manual/acro modes."
                },
                new ProductSpecifications
                {
                    Id = 5, DroneProductId = 5,
                    Sensor = "1/2.3-inch CMOS", PhotoResolution = "12MP", VideoResolution = "2.7K/30fps",
                    GimbalType = "3-axis mechanical", TransmissionSystem = "Enhanced Wi-Fi",
                    MaxTransmissionRange = "4 km (FCC) / 2 km (CE)", LiveViewQuality = "720p/30fps",
                    MaxFlightTime = "30 min", MaxSpeed = "46.8 km/h",
                    MaxWindResistance = "Level 5", ObstacleSensing = "None (beginner platform)",
                    GNSS = "GPS + GLONASS", Weight = "<249g",
                    OperatingTemperature = "0°C to 40°C",
                    Description = "Ultra-compact entry-level drone with simplified DJI Fly app control."
                },
                new ProductSpecifications
                {
                    Id = 6, DroneProductId = 6,
                    Sensor = "Full-frame Zenmuse X9-8K Air", PhotoResolution = "24MP", VideoResolution = "8K/75fps ProRes RAW, 8K/36fps CinemaDNG",
                    GimbalType = "Zenmuse X9-8K Air 3-axis", TransmissionSystem = "O3 Pro",
                    MaxTransmissionRange = "12 km dual-control / 15 km single", LiveViewQuality = "1080p/60fps (FPV cam)",
                    MaxFlightTime = "28 min", MaxSpeed = "94 km/h",
                    MaxWindResistance = "Level 7", ObstacleSensing = "Multi-directional",
                    GNSS = "Dual-antenna RTK high-precision", Weight = "4280g",
                    OperatingTemperature = "-20°C to 50°C",
                    Description = "Professional cinema drone with full-frame 8K camera, dual-pilot FPV operations."
                }
            );

            // ── Seed SpecificationCameras (FK -> ProductSpecifications) ──
            modelBuilder.Entity<SpecificationCamera>().HasData(
                new SpecificationCamera { Id = 1, ProductSpecificationsId = 1, SensorType = "1/1.3-inch CMOS", EffectivePixels = "48MP", LensFOV = "82.1°", IsoRange = "100-6400", PhotoFormats = "JPEG/DNG (48MP mode)", VideoFormats = "MP4/MOV (4K60 HDR)", SupportedSDCards = "microSD (up to 512GB)" },
                new SpecificationCamera { Id = 2, ProductSpecificationsId = 2, SensorType = "1-inch CMOS", EffectivePixels = "20MP", LensFOV = "84°", IsoRange = "100-12800", PhotoFormats = "JPEG/DNG (20MP)", VideoFormats = "MP4/MOV (5.4K30)", SupportedSDCards = "microSD (up to 256GB)" },
                new SpecificationCamera { Id = 3, ProductSpecificationsId = 3, SensorType = "4/3 CMOS Hasselblad (L2D-20c)", EffectivePixels = "20MP", LensFOV = "75°", IsoRange = "100-6400", PhotoFormats = "JPEG/DNG (20MP, Pro mode)", VideoFormats = "MP4/MOV (5.1K50, ProRes)", SupportedSDCards = "microSD (up to 2TB)" },
                new SpecificationCamera { Id = 4, ProductSpecificationsId = 4, SensorType = "1/2.3-inch CMOS ultra-wide", EffectivePixels = "12MP", LensFOV = "150°", IsoRange = "100-3200", PhotoFormats = "JPEG (12MP)", VideoFormats = "MP4 (4K60)", SupportedSDCards = "microSD (up to 256GB)" },
                new SpecificationCamera { Id = 5, ProductSpecificationsId = 5, SensorType = "1/2.3-inch CMOS", EffectivePixels = "12MP", LensFOV = "83°", IsoRange = "100-3200", PhotoFormats = "JPEG (12MP)", VideoFormats = "MP4 (2.7K30)", SupportedSDCards = "microSD (up to 256GB)" },
                new SpecificationCamera { Id = 6, ProductSpecificationsId = 6, SensorType = "Full-frame Zenmuse X9-8K", EffectivePixels = "24MP", LensFOV = "Interchangeable DL lenses", IsoRange = "100-800 (dual native)", PhotoFormats = "CinemaDNG/ProRes RAW", VideoFormats = "ProRes RAW 8K75 / CinemaDNG 8K36", SupportedSDCards = "CFexpress Type B + SSD" }
            );

            // ── Seed SpecificationBatteries (FK -> ProductSpecifications) ──
            modelBuilder.Entity<SpecificationBattery>().HasData(
                new SpecificationBattery { Id = 1, ProductSpecificationsId = 1, BatteryType = "Intelligent Flight Battery", Capacity = "2453 mAh", Voltage = "7.38V", ChargingTime = "56 min", MaxFlightTime = "34 min", OperatingTemp = "-10°C to 40°C" },
                new SpecificationBattery { Id = 2, ProductSpecificationsId = 2, BatteryType = "Intelligent Flight Battery", Capacity = "3500 mAh", Voltage = "11.55V", ChargingTime = "65 min", MaxFlightTime = "31 min", OperatingTemp = "-10°C to 40°C" },
                new SpecificationBattery { Id = 3, ProductSpecificationsId = 3, BatteryType = "Intelligent Flight Battery", Capacity = "5000 mAh", Voltage = "15.4V", ChargingTime = "70 min", MaxFlightTime = "46 min", OperatingTemp = "-10°C to 40°C" },
                new SpecificationBattery { Id = 4, ProductSpecificationsId = 4, BatteryType = "Intelligent Flight Battery", Capacity = "2000 mAh", Voltage = "22.2V", ChargingTime = "50 min", MaxFlightTime = "20 min", OperatingTemp = "-10°C to 40°C" },
                new SpecificationBattery { Id = 5, ProductSpecificationsId = 5, BatteryType = "Intelligent Flight Battery", Capacity = "2400 mAh", Voltage = "7.2V", ChargingTime = "55 min", MaxFlightTime = "30 min", OperatingTemp = "0°C to 40°C" },
                new SpecificationBattery { Id = 6, ProductSpecificationsId = 6, BatteryType = "TB51 Dual Batteries", Capacity = "5820 mAh each", Voltage = "26V", ChargingTime = "65 min", MaxFlightTime = "28 min", OperatingTemp = "-20°C to 50°C" }
            );
        }
    }
}
