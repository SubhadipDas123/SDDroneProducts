using DroneProductsApi.Data;
using DroneProductsApi.Models;
using Microsoft.EntityFrameworkCore;

namespace DroneProductsApi.Services
{
    public class DroneProductService : IDroneProductService
    {
        private readonly DroneDbContext _context;

        public DroneProductService(DroneDbContext context)
        {
            _context = context;
        }

        public async Task<DroneProduct?> GetProductWithSpecificationsAsync(int id)
        {
            return await _context.DroneProducts.FindAsync(id);
        }

        public async Task<IEnumerable<DroneProduct>> GetAllProductsAsync()
        {
            return await _context.DroneProducts.ToListAsync();
        }

        public async Task<DroneProduct> CreateProductAsync(DroneProduct product)
        {
            _context.DroneProducts.Add(product);
            await _context.SaveChangesAsync();
            return product;
        }

        public async Task<DroneProduct?> UpdateProductAsync(int id, DroneProduct product)
        {
            var existingProduct = await _context.DroneProducts.FindAsync(id);
            if (existingProduct == null) return null;

            existingProduct.Name = product.Name;
            existingProduct.StockQuantity =product.StockQuantity;
            existingProduct.Price = product.Price;
            existingProduct.Description = product.Description;
            existingProduct.ImageUrl = product.ImageUrl;
            existingProduct.IsAvailable = product.IsAvailable;
            existingProduct.FlightTime = product.FlightTime;
            existingProduct.MaxSpeed = product.MaxSpeed;
            existingProduct.CameraResolution =product.CameraResolution;
            existingProduct.Range = product.Range;
            existingProduct.Weight = product.Weight;
            existingProduct.PhotoResolution = product.PhotoResolution;

            await _context.SaveChangesAsync();
            return existingProduct;
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _context.DroneProducts.FindAsync(id);
            if (product == null) return false;

            _context.DroneProducts.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }

        // ── ProductSpecifications (with Camera & Battery relations) ──

        public async Task<ProductSpecifications?> GetSpecificationsByProductIdAsync(int productId)
        {
            return await _context.ProductSpecifications
                .Include(s => s.DroneProduct)
                .FirstOrDefaultAsync(s => s.DroneProductId == productId);
        }

        public async Task<IEnumerable<ProductSpecifications>> GetAllSpecificationsAsync()
        {
            return await _context.ProductSpecifications
                .Include(s => s.DroneProduct)
                .ToListAsync();
        }

        public async Task<ProductSpecifications> CreateSpecificationsAsync(ProductSpecifications specs)
        {
            _context.ProductSpecifications.Add(specs);
            await _context.SaveChangesAsync();
            return specs;
        }

        public async Task<ProductSpecifications?> UpdateSpecificationsAsync(int id, ProductSpecifications specs)
        {
            var existing = await _context.ProductSpecifications.FindAsync(id);
            if (existing == null) return null;

            existing.Sensor = specs.Sensor;
            existing.PhotoResolution = specs.PhotoResolution;
            existing.VideoResolution = specs.VideoResolution;
            existing.GimbalType = specs.GimbalType;
            existing.TransmissionSystem = specs.TransmissionSystem;
            existing.MaxTransmissionRange = specs.MaxTransmissionRange;
            existing.LiveViewQuality = specs.LiveViewQuality;
            existing.MaxFlightTime = specs.MaxFlightTime;
            existing.MaxSpeed = specs.MaxSpeed;
            existing.MaxWindResistance = specs.MaxWindResistance;
            existing.ObstacleSensing = specs.ObstacleSensing;
            existing.GNSS = specs.GNSS;
            existing.Weight = specs.Weight;
            existing.OperatingTemperature = specs.OperatingTemperature;
            existing.Description = specs.Description;
            existing.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteSpecificationsAsync(int id)
        {
            var specs = await _context.ProductSpecifications.FindAsync(id);
            if (specs == null) return false;

            _context.ProductSpecifications.Remove(specs);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<SpecificationCamera?> GetCameraBySpecIdAsync(int specId)
        {
            return await _context.SpecificationCameras
                .FirstOrDefaultAsync(c => c.ProductSpecificationsId == specId);
        }

        public async Task<SpecificationBattery?> GetBatteryBySpecIdAsync(int specId)
        {
            return await _context.SpecificationBatteries
                .FirstOrDefaultAsync(b => b.ProductSpecificationsId == specId);
        }
    }
}