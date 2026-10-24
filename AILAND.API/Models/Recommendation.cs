namespace AILAND.API.Models
{
    public class Recommendation
    {
        public int Id { get; set; }

        public int SoilReadingId { get; set; }

        public string CropName { get; set; } = string.Empty;

        public double SuitabilityPercentage { get; set; }

        public string Status { get; set; } = string.Empty;

        public string RecommendationText { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public SoilReading? SoilReading { get; set; }
    }
}