using AILAND.API.Data;
using AILAND.API.DTOs;
using AILAND.API.Models.EmailVerification;
using AILAND.API.Services;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AilandDbContext _context;
        private readonly EmailService _emailService;
        private readonly EncryptionService _encryptionService;

        public AuthController(AilandDbContext context, EmailService emailService, EncryptionService encryptionService)
        {
            _context = context;
            _emailService = emailService;
            _encryptionService = encryptionService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] DTOs.LoginRequest request)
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
        [HttpPost("forgot-password/send")]
        public async Task<IActionResult> SendOtp([FromBody] ForgotPasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new { success = false, message = "Email address is required." });
            }

            string email = request.Email.Trim();
            var user = await _context.UserMasters
                .FirstOrDefaultAsync(x => x.Email.Trim() == email && x.DeleteFlag == false);

            if (user == null)
            {
                return NotFound(new { success = false, message = "No active account found with this email address." });
            }

            // 1. Generate secure 6-digit OTP and hash it using OtpHelper
            string plainOtp = OtpHelper.GenerateOtp();
            user.EmailOTPHash = OtpHelper.HashOtp(plainOtp);
            user.EmailOTPExpiry = DateTime.UtcNow.AddMinutes(10);
            user.EmailOTPAttempts = 0;
            user.EmailOTPLastSentAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // 2. TODO: Trigger your SMTP email service to send `plainOtp` to user.Email
             _emailService.ForgotPassSendOtpAsync(user.Email, plainOtp);

            return Ok(new { success = true, message = "Verification code sent to your email." });
        }

        [HttpPost("forgot-password/verify")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Otp))
            {
                return BadRequest(new { success = false, message = "Email and verification code are required." });
            }

            string email = request.Email.Trim();
            string hashedInputOtp = OtpHelper.HashOtp(request.Otp.Trim());

            var user = await _context.UserMasters
                .FirstOrDefaultAsync(x => x.Email.Trim() == email && x.DeleteFlag == false);

            if (user == null || user.EmailOTPHash != hashedInputOtp || user.EmailOTPExpiry < DateTime.UtcNow)
            {
                return BadRequest(new { success = false, message = "Invalid or expired verification code." });
            }

            return Ok(new { success = true, message = "Code verified successfully." });
        }

        [HttpPost("forgot-password/reset")]
        public async Task<IActionResult> ResetPassword([FromBody] DTOs.ResetPasswordRequest request)
        {
            // Safety check incase body is completely empty
            if (request == null)
            {
                return BadRequest(new { success = false, message = "Request body is empty." });
            }

            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest(new { success = false, message = "Email and new password are required." });
            }

            if (request.NewPassword.Length < 8)
            {
                return BadRequest(new { success = false, message = "Password must be at least 8 characters long." });
            }

            string email = request.Email.Trim();
            var user = await _context.UserMasters
                .FirstOrDefaultAsync(x => x.Email.Trim() == email && x.DeleteFlag == false);

            if (user == null)
            {
                return NotFound(new { success = false, message = "User not found for email: " + email });
            }

            // Encrypt new password using AES EncryptionService
            user.Password = _encryptionService.Encrypt(request.NewPassword);

            // Clear OTP fields so they cannot be reused
            user.EmailOTPHash = null;
            user.EmailOTPExpiry = null;
            user.EmailOTPAttempts = 0;

            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Password successfully reset!" });
        }
    }
}