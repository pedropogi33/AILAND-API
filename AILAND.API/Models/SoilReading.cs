namespace AILAND.API.Models
{
    public class SoilReading
    {
        public int Id { get; set; }

        public string DeviceId { get; set; } = string.Empty;

        public double Moisture { get; set; }

        public double Temperature { get; set; }

        public double PH { get; set; }

        public double Nitrogen { get; set; }

        public double Phosphorus { get; set; }

        public double Potassium { get; set; }

        public DateTime ReadingDate { get; set; } = DateTime.UtcNow;
    }
}