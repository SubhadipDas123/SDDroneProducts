using DroneProductsApi.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace DroneProductsApi.Controllers
{
    /// <summary>
    /// Random test drone buyout simulator.
    /// Populates DroneBuyouts with random test payments between 2022-01-01 and 2029-01-01.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class DroneBuyoutTestsController : ControllerBase
    {
        private readonly DroneBuyoutSimulatorService _simulator;

        public DroneBuyoutTestsController(DroneBuyoutSimulatorService simulator)
        {
            _simulator = simulator;
        }

        /// <summary>
        /// Creates one sample test order for a drone, priced from the database,
        /// paid via a confirmed Stripe test-mode PaymentIntent and persisted.
        /// POST /api/DroneBuyoutTests/sample-order?droneId=1&amp;quantity=1
        /// </summary>
        [HttpPost("sample-order")]
        public async Task<IActionResult> SampleOrder(
            [FromQuery] int droneId,
            [FromQuery] int quantity = 1,
            [FromQuery] string? customerName = null,
            [FromQuery] string? email = null)
        {
            try
            {
                return Ok(await _simulator.CreateSampleOrderAsync(droneId, quantity, customerName, email));
            }
            catch (System.InvalidOperationException ex)
            {
                return NotFound(new { success = false, error = ex.Message });
            }
            catch (Stripe.StripeException ex)
            {
                return BadRequest(new { success = false, error = ex.Message, stripeError = ex.StripeError?.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        /// <summary>
        /// Runs a batch of random test buyouts.
        /// POST /api/DroneBuyoutTests/run?count=75&amp;batch=run-1&amp;seed=0
        /// </summary>
        [HttpPost("run")]
        public async Task<IActionResult> Run([FromQuery] int count = 75, [FromQuery] string? batch = null, [FromQuery] int seed = 0)
        {
            if (count <= 0 || count > 400)
                return BadRequest(new { error = "count must be between 1 and 400." });

            var label = string.IsNullOrWhiteSpace(batch)
                ? $"run-{DateTime.UtcNow:yyyyMMdd-HHmmss}"
                : batch!;

            try
            {
                var result = await _simulator.RunRandomBuyoutsAsync(count, label, seed);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message, batch = label });
            }
        }

        /// <summary>
        /// Summary of populated random test buyouts.
        /// GET /api/DroneBuyoutTests/summary?batch=run-1
        /// </summary>
        [HttpGet("summary")]
        public async Task<IActionResult> Summary([FromQuery] string? batch = null)
        {
            try
            {
                return Ok(await _simulator.GetSummaryAsync(batch));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Raw list of populated buyouts (optionally filtered by batch).
        /// GET /api/DroneBuyoutTests/list?batch=run-1&amp;limit=50
        /// </summary>
        [HttpGet("list")]
        public async Task<IActionResult> List([FromQuery] string? batch = null, [FromQuery] int limit = 100)
        {
            return Ok(await _simulator.GetRawAsync(batch, limit));
        }
    }
}