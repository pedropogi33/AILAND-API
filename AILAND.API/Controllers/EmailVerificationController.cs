
using AILAND.API.Models.EmailVerification;
using AILAND.API.Services;
using Microsoft.AspNetCore.Mvc;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmailVerificationController : ControllerBase
    {
        private readonly EmailVerificationService _emailVerificationService;

        public EmailVerificationController(
            EmailVerificationService emailVerificationService)
        {
            _emailVerificationService = emailVerificationService;
        }

        [HttpPost("send")]
        public async Task<IActionResult> Send(
            [FromBody] SendOtpRequest request)
        {
            var result =
                await _emailVerificationService.SendOtpAsync(request);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPost("verify")]
        public async Task<IActionResult> Verify(
            [FromBody] VerifyOtpRequest request)
        {
            var result =
                await _emailVerificationService.VerifyOtpAsync(request);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreateInitialAccountAsync([FromBody] CreateInitialAccountRequest request)
        {
            var result = await _emailVerificationService.CreateInitialAccountAsync(request);

            if (!result.Success)
            {
                return StatusCode(result.StatusCode, new
                {
                    success = result.Success,
                    message = result.Message
                });
            }

            return StatusCode(result.StatusCode, new
            {
                success = result.Success,
                message = result.Message
            });
        }
    }
}
