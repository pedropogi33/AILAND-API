using AILAND.API.Data;
using AILAND.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RecommendationController : ControllerBase
    {
        private readonly AilandDbContext _context;
        private readonly RecommendationService _recommendationService;

        public RecommendationController(
            AilandDbContext context,
            RecommendationService recommendationService)
        {
            _context = context;
            _recommendationService = recommendationService;
        }

        // GET: api/recommendation/latest
        [HttpGet("latest")]
        public async Task<IActionResult> GetLatestRecommendations()
        {
            var latestReading = await _context.SoilReadings
                .OrderByDescending(x => x.ReadingDate)
                .FirstOrDefaultAsync();

            if (latestReading == null)
            {
                return NotFound("No soil readings available.");
            }

            var recommendations =
                await _recommendationService
                    .GenerateRecommendationsAsync(latestReading);

            return Ok(recommendations);
        }

        // GET: api/recommendation/soil/5
        [HttpGet("soil/{soilReadingId}")]
        public async Task<IActionResult> GetRecommendationsForReading(
            int soilReadingId)
        {
            var soilReading = await _context.SoilReadings
                .FirstOrDefaultAsync(x => x.Id == soilReadingId);

            if (soilReading == null)
            {
                return NotFound("Soil reading not found.");
            }

            var recommendations =
                await _recommendationService
                    .GenerateRecommendationsAsync(soilReading);

            return Ok(recommendations);
        }

        // GET: api/recommendation/best
        [HttpGet("best")]
        public async Task<IActionResult> GetBestRecommendation()
        {
            var latestReading = await _context.SoilReadings
                .OrderByDescending(x => x.ReadingDate)
                .FirstOrDefaultAsync();

            if (latestReading == null)
            {
                return NotFound("No soil readings available.");
            }

            var recommendations =
                await _recommendationService
                    .GenerateRecommendationsAsync(latestReading);

            var best = recommendations
                .OrderByDescending(x => x.SuitabilityPercentage)
                .FirstOrDefault();

            if (best == null)
            {
                return NotFound("No crop recommendations available.");
            }

            return Ok(best);
        }
    }
}