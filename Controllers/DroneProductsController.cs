using DroneProductsApi.Models;
using DroneProductsApi.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Linq;

namespace DroneProductsApi.Controllers
{
    public class DroneProductsController : Controller
    {
        private readonly IDroneProductService _droneProductService;

        public DroneProductsController(IDroneProductService droneProductService)
        {
            _droneProductService = droneProductService;
        }

        public async Task<IActionResult> Index()
        {
            var droneProducts = await _droneProductService.GetAllProductsAsync();
            return View(droneProducts);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(DroneProduct droneProduct)
        {
            if (ModelState.IsValid)
            {
                await _droneProductService.CreateProductAsync(droneProduct);
                return RedirectToAction(nameof(Index));
            }
            return View(droneProduct);
        }

        public async Task<IActionResult> Details(int id)
        {
            var droneProduct = await _droneProductService.GetProductWithSpecificationsAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }
            return View(droneProduct);
        }

        public async Task<IActionResult> ProductSpecifications(int id)
        {
            var droneProduct = await _droneProductService.GetProductWithSpecificationsAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }

            // Load the related specification row (FK: DroneProduct → ProductSpecifications)
            var specs = await _droneProductService.GetSpecificationsByProductIdAsync(id);
            ViewBag.Specifications = specs;
            ViewBag.Camera = specs != null ? await _droneProductService.GetCameraBySpecIdAsync(specs.Id) : null;
            ViewBag.Battery = specs != null ? await _droneProductService.GetBatteryBySpecIdAsync(specs.Id) : null;

            return View(droneProduct);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var droneProduct = await _droneProductService.GetProductWithSpecificationsAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }
            return View(droneProduct);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, DroneProduct droneProduct)
        {
            if (id != droneProduct.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result = await _droneProductService.UpdateProductAsync(id, droneProduct);
                if (result == null)
                {
                    return NotFound();
                }
                return RedirectToAction(nameof(Index));
            }
            return View(droneProduct);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var droneProduct = await _droneProductService.GetProductWithSpecificationsAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }
            return View(droneProduct);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _droneProductService.DeleteProductAsync(id);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> FilterByPrice(decimal? minPrice, decimal? maxPrice)
        {
            var allProducts = await _droneProductService.GetAllProductsAsync();
            var filteredProducts = allProducts.Where(p => 
                (!minPrice.HasValue || p.Price >= minPrice) &&
                (!maxPrice.HasValue || p.Price <= maxPrice)
            ).ToList();
            
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            return View("Index", filteredProducts);
        }

        public async Task<IActionResult> FilterByFeatures(bool? hasActiveTrack, bool? hasFPVMode, bool? hasHyperlapse)
        {
            var allProducts = await _droneProductService.GetAllProductsAsync();
            var filteredProducts = allProducts.Where(p => 
                (!hasActiveTrack.HasValue || p.HasActiveTrack == hasActiveTrack) &&
                (!hasFPVMode.HasValue || p.HasFPVMode == hasFPVMode) &&
                (!hasHyperlapse.HasValue || p.HasHyperlapse == hasHyperlapse)
            ).ToList();
            
            return View("Index", filteredProducts);
        }

        public async Task<IActionResult> Compare(int[] ids)
        {
            if (ids == null || ids.Length == 0)
            {
                return RedirectToAction(nameof(Index));
            }
            
            var products = new List<DroneProduct>();
            foreach (var id in ids)
            {
                var product = await _droneProductService.GetProductWithSpecificationsAsync(id);
                if (product != null)
                {
                    products.Add(product);
                }
            }
            
            return View(products);
        }

        public async Task<IActionResult> Search(string searchTerm)
        {
            if (string.IsNullOrEmpty(searchTerm))
            {
                return RedirectToAction(nameof(Index));
            }
            
            var allProducts = await _droneProductService.GetAllProductsAsync();
            var searchResults = allProducts.Where(p => 
                p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            ).ToList();
            
            ViewBag.SearchTerm = searchTerm;
            return View("Index", searchResults);
        }

        public async Task<IActionResult> AvailableOnly()
        {
            var allProducts = await _droneProductService.GetAllProductsAsync();
            var availableProducts = allProducts.Where(p => p.IsAvailable).ToList();
            return View("Index", availableProducts);
        }
    }
}