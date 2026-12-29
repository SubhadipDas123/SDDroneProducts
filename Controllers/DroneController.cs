using DroneProductsApi.Data;
using DroneProductsApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace DroneProductsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DroneController : ControllerBase
    {
        private readonly DroneDbContext _context;

        public DroneController(DroneDbContext context)
        {
            _context = context;
        }

        // GET: api/drone
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DroneProduct>>> GetDroneProducts()
        {
            _context.DroneProducts.Load(); // Load the data from the database
            
            
            return await _context.DroneProducts.ToListAsync();
        

        }

        // GET: api/drone/5
        [HttpGet("{id}")]
        public async Task<ActionResult<DroneProduct>> GetDroneProduct(int id)
        {
            var droneProduct = await _context.DroneProducts.FindAsync(id);

            if (droneProduct == null)
            {
                return NotFound();
            }

            return droneProduct;
        }

        // POST: api/drone
        [HttpPost]
        public async Task<ActionResult<DroneProduct>> PostDroneProduct(DroneProduct droneProduct)
        {
            _context.DroneProducts.Add(droneProduct);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetDroneProduct", new { id = droneProduct.Id }, droneProduct);
        }

        // PUT: api/drone/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutDroneProduct(int id, DroneProduct droneProduct)
        {
            if (id != droneProduct.Id)
            {
                return BadRequest();
            }

            _context.Entry(droneProduct).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DroneProductExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // DELETE: api/drone/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDroneProduct(int id)
        {
            var droneProduct = await _context.DroneProducts.FindAsync(id);
            if (droneProduct == null)
            {
                return NotFound();
            }

            _context.DroneProducts.Remove(droneProduct);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool DroneProductExists(int id)
        {
            return _context.DroneProducts.Any(e => e.Id == id);
        }
    }
}