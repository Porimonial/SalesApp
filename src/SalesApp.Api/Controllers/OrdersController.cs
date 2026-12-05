using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly OrderService _orders;

        public OrdersController(OrderService orders)
        {
            _orders = orders;
        }

        [HttpGet("api/orders")]
        public async Task<IActionResult> List()
        {
            return Ok(await _orders.ListAsync());
        }

        [HttpPost("api/orders")]
        public async Task<IActionResult> Create([FromBody] OrderRequest request)
        {
            return Ok(await _orders.CreateAsync(request));
        }

        [HttpPut("api/orders/{id}")]
        public async Task<IActionResult> Update(long id, [FromBody] OrderRequest request)
        {
            return Ok(await _orders.UpdateAsync(id, request));
        }

        [HttpPost("api/orders/{id}/complete")]
        public async Task<IActionResult> Complete(long id)
        {
            return Ok(await _orders.CompleteAsync(id));
        }

        [HttpDelete("api/orders/{id}")]
        public async Task<IActionResult> Cancel(long id)
        {
            return Ok(new { rowsAffected = await _orders.CancelAsync(id) });
        }
    }
}
