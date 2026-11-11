namespace AILAND.API.Models
{
    public class SoilAdjustmentRecommendation
    {
        public string CropName { get; set; } = string.Empty;
        public double CurrentMoisture { get; set; }
        public double TargetMoistureMin { get; set; }
        public double TargetMoistureMax { get; set; }
        public double MoistureDev { get; set; }
        public string MoistureAdvice { get; set; } = string.Empty;

        public double CurrentPH { get; set; }
        public double TargetPHMin { get; set; }
        public double TargetPHMax { get; set; }
        public double PHDev { get; set; }
        public string PHAdvice { get; set; } = string.Empty;

        public double CurrentN { get; set; }
        public double TargetNMin { get; set; }
        public double TargetNMax { get; set; }
        public double NDev { get; set; }

        public double CurrentP { get; set; }
        public double TargetPMin { get; set; }
        public double TargetPMax { get; set; }
        public double PDev { get; set; }

        public double CurrentK { get; set; }
        public double TargetKMin { get; set; }
        public double TargetKMax { get; set; }
        public double KDev { get; set; }

        public double TargetMoisture { get; set; }
        public double TargetPH { get; set; }
        public double TargetN { get; set; }

        public double TargetP { get; set; }
        public double TargetK { get; set; }



        public string FertilizerAdvice { get; set; } = string.Empty;
    }
}