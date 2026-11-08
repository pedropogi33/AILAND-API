using AILAND.API.Data;
using AILAND.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CropController : ControllerBase
    {
        private readonly AilandDbContext _context;

        public CropController(AilandDbContext context)
        {
            _context = context;
        }

        // GET: api/crop
        [HttpGet]
        public async Task<IActionResult> GetCrops()
        {
            var crops = await _context.Crops
                .OrderBy(x => x.Name)
                .ToListAsync();

            return Ok(crops);
        }

        // GET: api/crop/1
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCrop(int id)
        {
            var crop = await _context.Crops
                .FirstOrDefaultAsync(x => x.Id == id);

            if (crop == null)
            {
                return NotFound("Crop not found.");
            }

            return Ok(crop);
        }

        // POST: api/crop
        [HttpPost]
        public async Task<IActionResult> CreateCrop(
            [FromBody] Crop crop)
        {
            if (crop == null)
            {
                return BadRequest("Invalid crop.");
            }

            crop.Id = 0;

            _context.Crops.Add(crop);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCrop),
                new { id = crop.Id },
                crop);
        }

        // PUT: api/crop/1
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCrop(
            int id,
            [FromBody] Crop updatedCrop)
        {
            var crop = await _context.Crops
                .FirstOrDefaultAsync(x => x.Id == id);

            if (crop == null)
            {
                return NotFound("Crop not found.");
            }

            crop.Name = updatedCrop.Name;
            crop.Category = updatedCrop.Category;
            crop.MinPH = updatedCrop.MinPH;
            crop.MaxPH = updatedCrop.MaxPH;
            crop.ImagePath = updatedCrop.ImagePath;
            crop.MinMoisture = updatedCrop.MinMoisture;
            crop.MaxMoisture = updatedCrop.MaxMoisture;
            crop.MinNitrogen = updatedCrop.MinNitrogen;
            crop.MaxNitrogen = updatedCrop.MaxNitrogen;
            crop.MinPhosphorus = updatedCrop.MinPhosphorus;
            crop.MaxPhosphorus = updatedCrop.MaxPhosphorus;
            crop.MinPotassium = updatedCrop.MinPotassium;
            crop.MaxPotassium = updatedCrop.MaxPotassium;
            crop.MinEC = updatedCrop.MinEC;
            crop.MaxEC = updatedCrop.MaxEC;
            crop.MinSoilTemp = updatedCrop.MinSoilTemp;
            crop.MaxSoilTemp = updatedCrop.MaxSoilTemp;
            crop.MinAirTemp = updatedCrop.MinAirTemp;
            crop.MaxAirTemp = updatedCrop.MaxAirTemp;
            crop.MinHumidity = updatedCrop.MinHumidity;
            crop.MaxHumidity = updatedCrop.MaxHumidity;

            await _context.SaveChangesAsync();

            return Ok(crop);
        }

        // DELETE: api/crop/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCrop(int id)
        {
            var crop = await _context.Crops
                .FirstOrDefaultAsync(x => x.Id == id);

            if (crop == null)
            {
                return NotFound("Crop not found.");
            }

            _context.Crops.Remove(crop);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}