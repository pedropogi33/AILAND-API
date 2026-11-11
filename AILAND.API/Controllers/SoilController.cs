using AILAND.API.Data;
using AILAND.API.Models;
using AILAND.API.Services;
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

            // --- AUTOMATED THRESHOLD CHECK & NOTIFICATION GENERATION ---
            if (reading.Moisture < 20.0)
            {
                _context.Notifications.Add(new Notifications
                {
                    DeviceId = reading.DeviceId,
                    Title = "Low Soil Moisture Alert",
                    Message = $"Moisture dropped to {reading.Moisture}% on device {reading.DeviceId}.",
                    Icon = "fa-tint",
                    LevelClass = "text-warning",
                    IsRead = false,
                    ReadingDate = DateTime.UtcNow
                });
            }

            if (reading.Temperature > 35.0)
            {
                _context.Notifications.Add(new Notifications
                {
                    DeviceId = reading.DeviceId,
                    Title = "High Temperature Warning",
                    Message = $"Temperature reached {reading.Temperature}°C on device {reading.DeviceId}.",
                    Icon = "fa-thermometer-full",
                    LevelClass = "text-danger",
                    IsRead = false,
                    ReadingDate = DateTime.UtcNow
                });
            }

            if (reading.PH < 5.5 || reading.PH > 7.5)
            {
                _context.Notifications.Add(new Notifications
                {
                    DeviceId = reading.DeviceId,
                    Title = "Abnormal pH Level",
                    Message = $"pH level is at {reading.PH} on device {reading.DeviceId}.",
                    Icon = "fa-flask",
                    LevelClass = "text-warning",
                    IsRead = false,
                    ReadingDate = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            // -----------------------------------------------------------

            return CreatedAtAction(
                nameof(GetReading),
                new { id = reading.Id },
                reading);
        }

        // GET: api/soil/notifications/unread
        [HttpGet("notifications/unread")]
        public async Task<IActionResult> GetUnreadNotifications()
        {
            var unread = await _context.Notifications
                .Where(n => !n.IsRead)
                .OrderByDescending(n => n.ReadingDate)
                .ToListAsync();

            return Ok(new { success = true, count = unread.Count, data = unread });
        }

        // POST: api/soil/notifications/mark-read/5
        [HttpPost("notifications/mark-read/{id:int}")]
        public async Task<IActionResult> MarkNotificationAsRead(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification == null)
            {
                return NotFound("Notification not found.");
            }

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // GET: api/soil/notifications/all
        [HttpGet("notifications/all")]
        public async Task<IActionResult> GetAllNotifications()
        {
            var all = await _context.Notifications
                .OrderByDescending(n => n.ReadingDate)
                .Take(50)
                .ToListAsync();

            return Ok(new { success = true, data = all });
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
        [HttpGet("ai-strategy")]
        public async Task<IActionResult> GetAiCropStrategy(int cropId, int userId, [FromServices] GeminiService geminiService)
        {
            var crop = await _context.Crops.FindAsync(cropId);
            if (crop == null) return NotFound("Crop not found.");

            var readings = await _context.SoilReadings
                .FromSqlInterpolated($"EXEC dbo.sp_GetLatestSoilReading @UserID={userId}")
                .AsNoTracking()
               .ToListAsync();

            var latestReading = readings.FirstOrDefault();

            if (latestReading == null) return NotFound("No sensor reading available.");

            string aiAdvice = await geminiService.GenerateCropStrategyAsync(
                crop.Name,
                latestReading.Moisture,
                latestReading.PH,
                latestReading.Nitrogen,
                latestReading.Phosphorus,
                latestReading.Potassium,
                latestReading.Temperature
            );

            return Ok(new { success = true, crop = crop.Name, advice = aiAdvice });
        }

        [HttpGet("adjustments")]
        public async Task<IActionResult> GetSoilAdjustment([FromQuery] int userId, [FromQuery] int cropId)
        {
            var crop = await _context.Crops.FindAsync(cropId);
            if (crop == null) return NotFound("Selected crop profile not found.");

            var readings = await _context.SoilReadings
                .FromSqlInterpolated($"EXEC dbo.sp_GetLatestSoilReading @UserID={userId}")
                .AsNoTracking()
                .ToListAsync();

            var latestReading = readings.FirstOrDefault();
            if (latestReading == null) return NotFound("No sensor reading available for user.");

            // Fallback defaults for optimal ranges if bounds are null in database
            double targetMinMoisture = crop.MinMoisture ?? 60.0;
            double targetMaxMoisture = crop.MaxMoisture ?? 80.0;
            double targetMinPH = crop.MinPH ?? 6.0;
            double targetMaxPH = crop.MaxPH ?? 7.0;

            double targetMinN = crop.MinNitrogen ?? 100.0;
            double targetMaxN = crop.MaxNitrogen ?? 150.0;
            double targetMinP = crop.MinPhosphorus ?? 50.0;
            double targetMaxP = crop.MaxPhosphorus ?? 90.0;
            double targetMinK = crop.MinPotassium ?? 100.0;
            double targetMaxK = crop.MaxPotassium ?? 160.0;

            // Use midpoints of optimal ranges for deviation calculations
            double targetMoistureMid = (targetMinMoisture + targetMaxMoisture) / 2.0;
            double targetPHMid = (targetMinPH + targetMaxPH) / 2.0;
            double targetNMid = (targetMinN + targetMaxN) / 2.0;
            double targetPMid = (targetMinP + targetMaxP) / 2.0;
            double targetKMid = (targetMinK + targetMaxK) / 2.0;

            double mDev = Math.Round(targetMoistureMid - latestReading.Moisture, 2);
            double phDev = Math.Round(targetPHMid - latestReading.PH, 2);
            double nDev = Math.Round(targetNMid - latestReading.Nitrogen, 2);
            double pDev = Math.Round(targetPMid - latestReading.Phosphorus, 2);
            double kDev = Math.Round(targetKMid - latestReading.Potassium, 2);

            string phAdvice = latestReading.PH < targetMinPH
                ? $"Apply agricultural lime to raise pH from current {latestReading.PH} toward target minimum {targetMinPH}."
                : latestReading.PH > targetMaxPH
                    ? $"Apply elemental sulfur to lower pH from current {latestReading.PH} toward target maximum {targetMaxPH}."
                    : "Soil pH is within optimal range.";

            string moistureAdvice = latestReading.Moisture < targetMinMoisture
                ? $"Increase irrigation schedule. Current moisture is below the {targetMinMoisture}% minimum threshold."
                : latestReading.Moisture > targetMaxMoisture
                    ? $"Reduce irrigation frequency. Current moisture exceeds the {targetMaxMoisture}% maximum threshold."
                    : "Soil moisture is currently optimal.";

            List<string> fertList = new List<string>();
            if (latestReading.Nitrogen < targetMinN) fertList.Add($"Apply Nitrogen boost (Urea) to reach target range {targetMinN}-{targetMaxN} mg/kg.");
            if (latestReading.Phosphorus < targetMinP) fertList.Add($"Apply Phosphorus boost (Superphosphate) to reach target range {targetMinP}-{targetMaxP} mg/kg.");
            if (latestReading.Potassium < targetMinK) fertList.Add($"Apply Potassium boost (Muriate of Potash) to reach target range {targetMinK}-{targetMaxK} mg/kg.");

            string fertAdvice = fertList.Count > 0
                ? string.Join(" ", fertList)
                : "Soil N-P-K nutrient levels satisfy crop requirements.";

            var result = new SoilAdjustmentRecommendation
            {
                CropName = crop.Name ?? "Unknown Crop",
                CurrentMoisture = latestReading.Moisture,
                TargetMoistureMin = targetMinMoisture,
                TargetMoistureMax = targetMaxMoisture,
                MoistureDev = mDev,
                MoistureAdvice = moistureAdvice,

                CurrentPH = latestReading.PH,
                TargetPHMin = targetMinPH,
                TargetPHMax = targetMaxPH,
                PHDev = phDev,
                PHAdvice = phAdvice,

                CurrentN = latestReading.Nitrogen,
                TargetNMin = targetMinN,
                TargetNMax = targetMaxN,
                NDev = nDev,

                CurrentP = latestReading.Phosphorus,
                TargetPMin = targetMinP,
                TargetPMax = targetMaxP,
                PDev = pDev,

                CurrentK = latestReading.Potassium,
                TargetKMin = targetMinK,
                TargetKMax = targetMaxK,
                KDev = kDev,

                FertilizerAdvice = fertAdvice
            };

            return Ok(result);
        }
    }
}