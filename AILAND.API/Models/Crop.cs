namespace AILAND.API.Models
{
    public class Crop
    {
        public int Id { get; set; }

        public string? Name { get; set; } = string.Empty;

        public string? Category { get; set; } = string.Empty;

        public string? ImagePath { get; set; } = string.Empty;

        public double? MinPH { get; set; }

        public double? MaxPH { get; set; }

        public double? MinMoisture { get; set; }

        public double? MaxMoisture { get; set; }

        public double? MinNitrogen { get; set; }

        public double? MaxNitrogen { get; set; }

        public double? MinPhosphorus { get; set; }

        public double? MaxPhosphorus { get; set; }

        public double? MinPotassium { get; set; }

        public double? MaxPotassium { get; set; }

        public double? MinEC { get; set; }

        public double? MaxEC { get; set; }

        public double? MinSoilTemp { get; set; }

        public double? MaxSoilTemp { get; set; }

        public double? MinAirTemp { get; set; }

        public double? MaxAirTemp { get; set; }

        public double? MinHumidity { get; set; }

        public double? MaxHumidity { get; set; }
    }
}