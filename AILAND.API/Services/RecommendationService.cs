using AILAND.API.Data;
using AILAND.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AILAND.API.Services
{
    public class RecommendationService
    {
        private readonly AilandDbContext _context;

        public RecommendationService(AilandDbContext context)
        {
            _context = context;
        }

        public async Task<List<Recommendation>> GenerateRecommendationsAsync(
            SoilReading soilReading)
        {
            var crops = await _context.Crops.ToListAsync();

            var recommendations = new List<Recommendation>();

            foreach (var crop in crops)
            {
                double score = CalculateSuitability(soilReading, crop);

                string status;

                if (score >= 80)
                    status = "Highly Suitable";
                else if (score >= 60)
                    status = "Suitable";
                else if (score >= 40)
                    status = "Moderately Suitable";
                else
                    status = "Not Suitable";

                string action = GenerateAction(soilReading, crop);

                recommendations.Add(new Recommendation
                {
                    SoilReadingId = soilReading.Id,
                    CropName = crop.Name,
                    SuitabilityPercentage = Math.Round(score, 2),
                    Status = status,
                    RecommendationText =
                        $"{crop.Name} has a suitability score of {Math.Round(score, 2)}%.",
                    Action = action
                });
            }

            return recommendations
                .OrderByDescending(x => x.SuitabilityPercentage)
                .ToList();
        }

        private double CalculateSuitability(
            SoilReading soil,
            Crop crop)
        {
            int parametersMatched = 0;
            int totalParameters = 5;

            if (soil.PH >= crop.MinPH &&
                soil.PH <= crop.MaxPH)
            {
                parametersMatched++;
            }

            if (soil.Moisture >= crop.MinMoisture &&
                soil.Moisture <= crop.MaxMoisture)
            {
                parametersMatched++;
            }

            if (soil.Nitrogen >= crop.MinNitrogen &&
                soil.Nitrogen <= crop.MaxNitrogen)
            {
                parametersMatched++;
            }

            if (soil.Phosphorus >= crop.MinPhosphorus &&
                soil.Phosphorus <= crop.MaxPhosphorus)
            {
                parametersMatched++;
            }

            if (soil.Potassium >= crop.MinPotassium &&
                soil.Potassium <= crop.MaxPotassium)
            {
                parametersMatched++;
            }

            return (double)parametersMatched / totalParameters * 100;
        }

        private string GenerateAction(
            SoilReading soil,
            Crop crop)
        {
            var actions = new List<string>();

            if (soil.Moisture < crop.MinMoisture)
            {
                actions.Add("Increase irrigation.");
            }
            else if (soil.Moisture > crop.MaxMoisture)
            {
                actions.Add("Reduce irrigation and check drainage.");
            }

            if (soil.PH < crop.MinPH)
            {
                actions.Add("Soil pH is low. Consider applying an appropriate soil amendment.");
            }
            else if (soil.PH > crop.MaxPH)
            {
                actions.Add("Soil pH is high. Consider appropriate soil management.");
            }

            if (soil.Nitrogen < crop.MinNitrogen)
            {
                actions.Add("Nitrogen level is low. Consider nitrogen supplementation.");
            }

            if (soil.Phosphorus < crop.MinPhosphorus)
            {
                actions.Add("Phosphorus level is low. Consider phosphorus supplementation.");
            }

            if (soil.Potassium < crop.MinPotassium)
            {
                actions.Add("Potassium level is low. Consider potassium supplementation.");
            }

            if (!actions.Any())
            {
                return "Soil parameters are within the recommended range.";
            }

            return string.Join(" ", actions);
        }
    }
}