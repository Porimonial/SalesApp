using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using SalesApp.Api.Services;

namespace SalesApp.Api.Controllers
{
    [ApiController]
    public class WriteOffsController : ControllerBase
    {
        private readonly WriteOffService _writeOffs;

        public WriteOffsController(WriteOffService writeOffs)
        {
            _writeOffs = writeOffs;
        }

        [HttpGet("api/writeoffs")]
        public async Task<IActionResult> List()
        {
            return Ok(await _writeOffs.ListAsync());
        }

        [HttpPost("api/writeoffs")]
        public async Task<IActionResult> Create([FromBody] WriteOffRequest request)
        {
            return Ok(await _writeOffs.CreateAsync(request));
        }

        [HttpDelete("api/writeoffs/{id}")]
        public async Task<IActionResult> Delete(long id)
        {
            return Ok(new { rowsAffected = await _writeOffs.DeleteAsync(id) });
        }
    }
}
