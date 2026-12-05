using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    [ApiController]
    public class StockController : ControllerBase
    {
        private readonly ReportsService _reports;

        public StockController(ReportsService reports)
        {
            _reports = reports;
        }

        [HttpGet("api/dashboard")]
        public async Task<IActionResult> Dashboard([FromQuery] string date, [FromQuery] long? excludeOrderId)
        {
            return Ok(await _reports.GetDashboardAsync(date, excludeOrderId));
        }

        [HttpGet("api/reports/stock")]
        public async Task<IActionResult> Report([FromQuery] string date)
        {
            return Ok(await _reports.GetStockReportAsync(date));
        }
    }
}
