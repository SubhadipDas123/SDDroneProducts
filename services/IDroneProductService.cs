using DroneProductsApi.Models;

namespace DroneProductsApi.Services
{
    public interface IDroneProductService
    {
        Task<DroneProduct?> GetProductWithSpecificationsAsync(int id);
        Task<IEnumerable<DroneProduct>> GetAllProductsAsync();
        Task<DroneProduct> CreateProductAsync(DroneProduct product);
        Task<DroneProduct?> UpdateProductAsync(int id, DroneProduct product);
        Task<bool> DeleteProductAsync(int id);

        // ProductSpecifications relations (DroneProduct → ProductSpecifications → Camera/Battery)
        Task<ProductSpecifications?> GetSpecificationsByProductIdAsync(int productId);
        Task<IEnumerable<ProductSpecifications>> GetAllSpecificationsAsync();
        Task<ProductSpecifications> CreateSpecificationsAsync(ProductSpecifications specs);
        Task<ProductSpecifications?> UpdateSpecificationsAsync(int id, ProductSpecifications specs);
        Task<bool> DeleteSpecificationsAsync(int id);
        Task<SpecificationCamera?> GetCameraBySpecIdAsync(int specId);
        Task<SpecificationBattery?> GetBatteryBySpecIdAsync(int specId);
    }
}