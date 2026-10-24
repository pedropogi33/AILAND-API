using AILAND.API.Data;
using AILAND.API.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AilandDbContext _context;

        public AuthController(AilandDbContext context)
        {
            _context = context;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (request == null)
            {
                return BadRequest(new LoginResponse
                {
                    Success = false,
                    Message = "Invalid request."
                });
            }

            if (string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new LoginResponse
                {
                    Success = false,
                    Message = "Username and password are required."
                });
            }

            string username = request.Username.Trim();
            string password = request.Password.Trim();

            var user = await _context.UserMasters
                             .AsNoTracking()
                             .FirstOrDefaultAsync(x =>
                                 x.Username.Trim() == username &&
                                 x.Password.Trim() == password &&
                                 x.DeleteFlag == false);

            if (user == null)
            {
                return Unauthorized(new LoginResponse
                {
                    Success = false,
                    Message = "Invalid username or password."
                });
            }

            var response = new LoginResponse
            {
                Success = true,
                Message = "Login successful.",
                User = new UserInfo
                {
                    ID = user.ID,
                    FirstName = user.FirstName?.Trim(),
                    MiddleName = user.MiddleName?.Trim(),
                    LastName = user.LastName?.Trim(),
                    Email = user.Email?.Trim(),
                    ContactNo = user.ContactNo?.Trim(),
                    Address = user.Address?.Trim(),
                    Position = user.Position?.Trim(),
                    Username = user.Username?.Trim(),
                    ProfilePicture = user.ProfilePicture?.Trim(),
                    AccessType = user.AccessType
                }
            };

            return Ok(response);
        }
    }
}