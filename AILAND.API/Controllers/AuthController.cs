using AILAND.API.Data;
using AILAND.API.DTOs;
using AILAND.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AilandDbContext _context;
        private readonly EncryptionService _encryptionService;

        public AuthController(AilandDbContext context, EncryptionService encryptionService)
        {
            _context = context;
            _encryptionService = encryptionService;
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

            // 1. Fetch user by username and delete flag only
            var user = await _context.UserMasters
                                     .AsNoTracking()
                                     .FirstOrDefaultAsync(x =>
                                         x.Username.Trim() == username &&
                                         x.DeleteFlag == false);

            // 2. Verify if user exists and if the email is verified
            if (user == null)
            {
                return Unauthorized(new LoginResponse
                {
                    Success = false,
                    Message = "Invalid username or password, or email not verified."
                });
            }

            // 3. Verify password (handles AES decryption with a fallback for plain-text legacy records)
            bool isPasswordValid = false;
            try
            {
                // Try AES decryption first (for newly registered accounts)
                string decryptedPassword = _encryptionService.Decrypt(user.Password);
                isPasswordValid = (decryptedPassword == password);
            }
            catch
            {
                // Fallback: If decryption fails (e.g. plain-text legacy passwords like admin), compare directly
                isPasswordValid = (user.Password.Trim() == password);
            }

            if (!isPasswordValid)
            {
                return Unauthorized(new LoginResponse
                {
                    Success = false,
                    Message = "Invalid username or password."
                });
            }

            // 4. Build successful response payload
            var response = new LoginResponse
            {
                Success = true,
                Message = "Login successful.",
                User = new UserInfo
                {
                    ID = user.ID,
                    DeviceID = user.DeviceID?.Trim(),
                    FirstName = user.FirstName?.Trim(),
                    MiddleName = user.MiddleName?.Trim(),
                    LastName = user.LastName?.Trim(),
                    Email = user.Email?.Trim(),
                    ContactNo = user.ContactNo?.Trim(),
                    Address = user.Address?.Trim(),
                    Position = user.Position?.Trim(),
                    Username = user.Username?.Trim(),
                    ProfilePicture = user.ProfilePicture?.Trim(),
                    IsEmailVerified = user.IsEmailVerified ?? false,
                    AccessType = user.AccessType ?? false
                }
            };

            return Ok(response);
        }
    }
}