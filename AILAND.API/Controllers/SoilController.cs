using AILAND.API.Data;
using AILAND.API.Models;
using AILAND.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SoilController : ControllerBase
    {
        private readonly AilandDbContext _context;
        private readonly IConfiguration _configuration;
        private static readonly TimeZoneInfo PhTimeZone = GetPhilippineTimeZone();

        public SoilController(AilandDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }
        private static TimeZoneInfo GetPhilippineTimeZone()
        {
            string[] candidateIds =
            {
                "Singapore Standard Time",
                "Asia/Manila",
                "Taipei Standard Time"
            };

            foreach (var id in candidateIds)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {

                }
                catch (InvalidTimeZoneException)
                {
                 
                }
            }

            return TimeZoneInfo.CreateCustomTimeZone(
                "PHT",
                TimeSpan.FromHours(8),
                "Philippine Standard Time",
                "Philippine Standard Time");
        }
        // POST: api/soil
        [HttpPost]
        public async Task<IActionResult> CreateReading([FromBody] SoilReading reading)
        {
            if (reading == null)
            {
                return BadRequest("Invalid soil reading.");
            }

            if (string.IsNullOrWhiteSpace(reading.DeviceId))
            {
                return BadRequest("DeviceId is required.");
            }

            var nowPh = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, PhTimeZone);

            reading.Id = 0;
            reading.ReadingDate = nowPh;

            _context.SoilReadings.Add(reading);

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
                    ReadingDate = nowPh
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
                    ReadingDate = nowPh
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
                    ReadingDate = nowPh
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
        public async Task<IActionResult> GetUnreadNotifications([FromQuery] string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return BadRequest(new { success = false, message = "Device ID is required." });

            var unread = await _context.Notifications
                .Where(n => n.DeviceId == deviceId && !n.IsRead)
                .OrderByDescending(n => n.ReadingDate)
                .ToListAsync();

            return Ok(new { success = true, count = unread.Count, data = unread });
        }
        //public async Task<IActionResult> GetUnreadNotifications()
        //{
        //    var unread = await _context.Notifications
        //        .Where(n => !n.IsRead)
        //        .OrderByDescending(n => n.ReadingDate)
        //        .ToListAsync();

        //    return Ok(new { success = true, count = unread.Count, data = unread });
        //}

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
        public async Task<IActionResult> GetAllNotifications([FromQuery] string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
                return BadRequest(new { success = false, message = "Device ID is required." });

            var all = await _context.Notifications
                .Where(n => n.DeviceId == deviceId)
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
        [HttpPost("email-report")]
        public async Task<IActionResult> EmailSoilReport([FromBody] SoilReportEmailRequest request)
        {
            if (string.IsNullOrEmpty(request?.Email))
            {
                return BadRequest(new { success = false, message = "Recipient email is required." });
            }

            try
            {
                string senderEmail = _configuration["EmailSettings:SenderEmail"];
                string appPassword = _configuration["EmailSettings:AppPassword"];

                var readings = await _context.SoilReadings
                      .FromSqlInterpolated(
                          $"EXEC dbo.sp_GetSoilReading @UserID={request.ID}")
                      .AsNoTracking()
                      .ToListAsync();

                var reading = readings.FirstOrDefault();

                var query = readings.AsQueryable();

                if (!string.IsNullOrEmpty(request.DeviceId))
                {
                    query = query.Where(r => request.DeviceId.Equals(r.DeviceId, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrEmpty(request.ThresholdFlag))
                {
                    if (request.ThresholdFlag == "LOW_MOISTURE")
                        query = query.Where(r => r.Moisture < 30);
                    else if (request.ThresholdFlag == "PH_ABNORMAL")
                        query = query.Where(r => r.PH < 6.0 || r.PH > 7.5);
                    else if (request.ThresholdFlag == "CRITICAL_TEMP")
                        query = query.Where(r => r.Temperature > 35);
                }

                if (DateTime.TryParse(request.StartDate, out DateTime startDt) && DateTime.TryParse(request.EndDate, out DateTime endDt))
                {
                    endDt = endDt.Date.AddDays(1).AddSeconds(-1);
                    query = query.Where(r => r.ReadingDate >= startDt && r.ReadingDate <= endDt);
                }

                var exportList = query.OrderByDescending(r => r.ReadingDate).ToList();

                var csvBuilder = new StringBuilder();
                csvBuilder.AppendLine("Log ID,Timestamp,Device ID,Moisture (%),pH Level,Temperature (C),Health Status");

                foreach (var r in exportList)
                {
                    string status = r.Moisture < 30 ? "Low Moisture" : (r.PH < 6.0 || r.PH > 7.5 ? "pH Abnormal" : "Optimal");
                    csvBuilder.AppendLine($"#LOG-{r.Id},\"{r.ReadingDate:yyyy-MM-dd HH:mm:ss}\",{r.DeviceId},{r.Moisture},{r.PH},{r.Temperature},{status}");
                }

                byte[] fileBytes = Encoding.UTF8.GetBytes(csvBuilder.ToString());
                string fileName = $"AILAND_HistoryLogs_{DateTime.Now:yyyyMMdd_HHmm}.csv";

                using (var memoryStream = new MemoryStream(fileBytes))
                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(senderEmail, "AILAND Notifications");
                    mail.To.Add(request.Email);
                    mail.Subject = "AILAND Soil Telemetry History Logs Report";
                    mail.Body = $"Attached is your requested soil telemetry history report ({exportList.Count} records).\n\nGenerated on: {DateTime.Now:MMM dd, yyyy hh:mm tt}";
                    mail.Attachments.Add(new Attachment(memoryStream, fileName, "text/csv"));

                    using (var smtp = new SmtpClient("smtp.gmail.com", 587))
                    {
                        smtp.Credentials = new NetworkCredential(senderEmail, appPassword);
                        smtp.EnableSsl = true;
                        await smtp.SendMailAsync(mail);
                    }
                }

                return Ok(new { success = true, message = $"Report successfully sent to {request.Email}." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Failed to send email: " + ex.Message });
            }
        }
    }
}
