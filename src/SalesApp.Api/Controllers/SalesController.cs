using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    [ApiController]
    public class SalesController : ControllerBase
    {
        private readonly SalesService _sales;
        private readonly ReportsService _reports;

        public SalesController(SalesService sales, ReportsService reports)
        {
            _sales = sales;
            _reports = reports;
        }

        [HttpPost("api/sales")]
        public async Task<IActionResult> Create([FromBody] SaleRequest request)
        {
            var result = await _sales.CreateAsync(request);
            return Ok(result);
        }

        [HttpDelete("api/sales/{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var affected = await _sales.DeleteAsync(id);
            return Ok(new { deleted = affected });
        }

        [HttpGet("api/reports/sales")]
        public async Task<IActionResult> Report([FromQuery] string date)
        {
            return Ok(await _reports.GetSalesReportAsync(date));
        }
    }
}
