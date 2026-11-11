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
        public string? PHContext { get; set; } = string.Empty;

        public double? MinMoisture { get; set; }
        public double? MaxMoisture { get; set; }
        public string? MoistureContext { get; set; } = string.Empty;

        public double? MinNitrogen { get; set; }
        public double? MaxNitrogen { get; set; }
        public string? NitrogenContext { get; set; } = string.Empty;

        public double? MinPhosphorus { get; set; }
        public double? MaxPhosphorus { get; set; }
        public string? PhosphorusContext { get; set; } = string.Empty;

        public double? MinPotassium { get; set; }
        public double? MaxPotassium { get; set; }
        public string? PotassiumContext { get; set; } = string.Empty;

        public double? MinEC { get; set; }
        public double? MaxEC { get; set; }
        public string? ECContext { get; set; } = string.Empty;

        public double? MinSoilTemp { get; set; }
        public double? MaxSoilTemp { get; set; }
        public string? SoilTempContext { get; set; } = string.Empty;

        public double? MinAirTemp { get; set; }
        public double? MaxAirTemp { get; set; }
        public string? AirTempContext { get; set; } = string.Empty;

        public double? MinHumidity { get; set; }
        public double? MaxHumidity { get; set; }
        public string? HumidityContext { get; set; } = string.Empty;
    }
}