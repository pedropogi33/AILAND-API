using AILAND.API.Data;
using AILAND.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SoilController : ControllerBase
    {
        private readonly AilandDbContext _context;

        public SoilController(AilandDbContext context)
        {
            _context = context;
        }

        // POST: api/soil
        [HttpPost]
        public async Task<IActionResult> CreateReading(
            [FromBody] SoilReading reading)
        {
            if (reading == null)
            {
                return BadRequest("Invalid soil reading.");
            }

            if (string.IsNullOrWhiteSpace(reading.DeviceId))
            {
                return BadRequest("DeviceId is required.");
            }

            reading.Id = 0;

            if (reading.ReadingDate == default)
            {
                reading.ReadingDate = DateTime.UtcNow;
            }

            _context.SoilReadings.Add(reading);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetReading),
                new { id = reading.Id },
                reading);
        }

        // GET: api/soil
        [HttpGet]
        public async Task<IActionResult> GetAllReadings()
        {
            var readings = await _context.SoilReadings
                .OrderByDescending(x => x.ReadingDate)
                .ToListAsync();

            return Ok(readings);
        }

        // GET: api/soil/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetReading(int id)
        {
            var readings = await _context.SoilReadings
                .FromSqlInterpolated(
                    $"EXEC dbo.sp_GetSoilReading @UserID={id}")
                .AsNoTracking()
                .ToListAsync();

            if (readings.Count == 0)
            {
                return NotFound("No soil readings found.");
            }

            return Ok(readings);
        }

        // GET: api/soil/latest/5
        [HttpGet("latest/{id}")]
        public async Task<IActionResult> GetLatestReading(int id)
        {
            var readings = await _context.SoilReadings
                   .FromSqlInterpolated(
                       $"EXEC dbo.sp_GetLatestSoilReading @UserID={id}")
                   .AsNoTracking()
                   .ToListAsync();

            var reading = readings.FirstOrDefault(); 

            if (reading == null)
            {
                return NotFound("Soil reading not found.");
            }

            return Ok(reading);
        }
        [HttpGet("history/{userId:int}")]
        public async Task<IActionResult> GetSoilReadingsByMonth(int userId,[FromQuery] int? month = null,[FromQuery] int? year = null)
        {
            try
            {
                var readings = await _context.SoilReadings
                    .FromSqlInterpolated($@"EXEC dbo.sp_GetSoilReadingsByMonth @UserID = {userId}, @Month = {month}, @Year = {year}")
                    .AsNoTracking()
                    .ToListAsync();

                if (readings.Count == 0)
                    return NotFound("No soil readings found for the selected month.");

                return Ok(readings);
            }
            catch (Exception ex)
            {
                // Log the exception in production.
                return StatusCode(500, new
                {
                    message = "An error occurred while retrieving soil readings."
                });
            }
        }
        // GET: api/soil/device/ESP32-001
        [HttpGet("device/{deviceId}")]
        public async Task<IActionResult> GetDeviceReadings(
            string deviceId)
        {
            var readings = await _context.SoilReadings
                .Where(x => x.DeviceId == deviceId)
                .OrderByDescending(x => x.ReadingDate)
                .ToListAsync();

            return Ok(readings);
        }

        // GET: api/soil/history?limit=20
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
            [FromQuery] int limit = 20)
        {
            if (limit <= 0)
            {
                limit = 20;
            }

            if (limit > 100)
            {
                limit = 100;
            }

            var readings = await _context.SoilReadings
                .OrderByDescending(x => x.ReadingDate)
                .Take(limit)
                .ToListAsync();

            return Ok(readings);
        }
    }
}