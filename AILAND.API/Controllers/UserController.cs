using AILAND.API.Data;
using AILAND.API.Models; 
using AILAND.API.Services;
using Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace AILAND.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly AilandDbContext _context; 
        private readonly EncryptionService _encryptionService;

        public UserController(AilandDbContext context, EncryptionService encryptionService)
        {
            _context = context;
            _encryptionService = encryptionService;
        }

        // GET: api/user/profile/{userId}
        [HttpGet("profile/{userId}")]
        public async Task<IActionResult> GetUserProfile(int userId)
        {
            try
            {
                var user = await _context.UserMasters
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.ID == userId);

                if (user == null)
                {
                    return NotFound(new { message = "User profile not found." });
                }

                return Ok(new
                {
                    id = user.ID,
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    username = user.Username,
                    email = user.Email
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving profile: " + ex.Message });
            }
        }

        // PUT: api/user/update/{userId}
        [HttpPut("update/{userId}")]
        public async Task<IActionResult> UpdateUserProfile(int userId, [FromBody] UpdateProfileDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var user = await _context.UserMasters.FirstOrDefaultAsync(u => u.ID == userId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found." });
                }

                bool usernameExists = await _context.UserMasters
                    .AnyAsync(u => u.Username == request.Username.Trim() && u.ID != userId);

                if (usernameExists)
                {
                    return BadRequest("Username is already taken by another account.");
                }

                user.FirstName = request.FirstName.Trim();
                user.LastName = request.LastName.Trim();
                user.Username = request.Username.Trim();

                if (!string.IsNullOrWhiteSpace(request.Password))
                {
                    user.Password = _encryptionService.Encrypt(request.Password);
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Profile updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error updating profile: " + ex.Message);
            }
        }
    }
}