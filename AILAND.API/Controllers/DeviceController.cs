using AILAND.API.Data;
using AILAND.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeviceController : ControllerBase
    {
        private readonly AilandDbContext _context;

        public DeviceController(AilandDbContext context)
        {
            _context = context;
        }

        // GET: api/device/user/5
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetDevicesByUser(int userId)
        {
            try
            {
                var user = await _context.UserMasters
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.ID == userId);

                if (user == null || string.IsNullOrEmpty(user.DeviceID))
                {
                    return NotFound("No device linked to this user.");
                }

                var deviceList = new[]
                {
                    new
                    {
                        DeviceId = user.DeviceID,
                        DeviceName = string.IsNullOrEmpty(user.DeviceName) ? "AILAND Node" : user.DeviceName,
                        LastSeen = user.LastSeen
                    }
                };

                return Ok(deviceList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving device.", details = ex.Message });
            }
        }

        // GET: api/device/ESP32-001
        [HttpGet("{deviceId}")]
        public async Task<IActionResult> GetDeviceByHardwareId(string deviceId)
        {
            try
            {
                var user = await _context.UserMasters
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.DeviceID == deviceId);

                if (user == null)
                {
                    return NotFound("Device not found.");
                }

                var deviceDto = new
                {
                    DeviceId = user.DeviceID,
                    DeviceName = string.IsNullOrEmpty(user.DeviceName) ? "AILAND Node" : user.DeviceName,
                    LastSeen = user.LastSeen
                };

                return Ok(deviceDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving device.", details = ex.Message });
            }
        }

        // POST: api/device/heartbeat (Called by ESP32 hardware)
        [HttpPost("heartbeat")]
        public async Task<IActionResult> PostHeartbeat([FromBody] DeviceHeartbeatDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.DeviceId))
            {
                return BadRequest("Invalid heartbeat payload.");
            }

            try
            {
                var user = await _context.UserMasters
                    .FirstOrDefaultAsync(x => x.DeviceID == dto.DeviceId);

                if (user == null)
                {
                    return NotFound("Device ID is not linked to any user.");
                }

                user.LastSeen = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Heartbeat recorded." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating heartbeat.", details = ex.Message });
            }
        }

        // PUT: api/device/update/5 (Called when assigning or updating device configuration for a user)
        [HttpPut("update/{userId:int}")]
        public async Task<IActionResult> UpdateUserDevice(int userId, [FromBody] DeviceUpdateDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.DeviceId))
            {
                return BadRequest("Device ID is required.");
            }

            try
            {
                var user = await _context.UserMasters
                    .FirstOrDefaultAsync(x => x.ID == userId);

                if (user == null)
                {
                    return NotFound("User not found.");
                }

                string oldDeviceId = user.DeviceID;

                user.DeviceID = dto.DeviceId.Trim();
                user.DeviceName = string.IsNullOrWhiteSpace(dto.DeviceName) ? "AILAND Node" : dto.DeviceName.Trim();

                // Reset LastSeen if a brand new device ID is being bound
                if (oldDeviceId != user.DeviceID)
                {
                    user.LastSeen = null;
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Device assignment updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating device assignment.", details = ex.Message });
            }
        }
    }

    public class DeviceHeartbeatDto
    {
        public string DeviceId { get; set; }
    }

    public class DeviceUpdateDto
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
    }
}