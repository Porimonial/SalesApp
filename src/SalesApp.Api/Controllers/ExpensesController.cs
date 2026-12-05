using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExpensesController : ControllerBase
    {
        private readonly ExpenseRecognitionService _recognition;

        public ExpensesController(ExpenseRecognitionService recognition)
        {
            _recognition = recognition;
        }

        [HttpPost("recognize")]
        [RequestSizeLimit(10_000_000)]
        public IActionResult Recognize([FromForm] IFormFile file)
        {
            var result = _recognition.Recognize(file);
            return Ok(result);
        }
    }
}
