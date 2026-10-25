using AILAND.API.Models.Registration;
using AILAND.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RegistrationController : ControllerBase
    {
        private readonly RegistrationService _registrationService;

        public RegistrationController(RegistrationService registrationService)
        {
            _registrationService = registrationService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] CreateRegistrationRequest request)
        {
            if (request == null)
                return BadRequest(new { success = false, message = "Invalid registration data." });

            var result = await _registrationService.RegisterInitialUserAsync(request);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(new { success = true, message = result.Message });
        }
    }
}