using AILAND.API.Data;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace AILAND.API.Services
{
    public class GeminiService
    {
        private readonly AilandDbContext _context;
        private readonly Client _client;

        public GeminiService(IConfiguration configuration, AilandDbContext context)
        {
            string apiKey = configuration["GeminiSettings:ApiKey"] ?? configuration["GeminiSettings:ApiKey"];
            _client = new Client(apiKey: apiKey);
            _context = context;
        }

        public async Task<string> GenerateCropStrategyAsync(string cropName, double curMoisture, double curPH, double curN, double curP, double curK, double curTemp)
        {

            var cropData = await _context.Crops.FirstOrDefaultAsync(c => c.Name.ToLower() == cropName.ToLower());

            if (cropData == null)
            {
                return $"Error: RRL baseline guidelines for '{cropName}' not found in the database.";
            }

            string prompt = $@"
                                You are an expert AI Agronomist for the AILAND smart farming system. 
                                Analyze the real-time telemetry for **{cropName}** by strictly comparing it against the official RRL target thresholds and qualitative literature context provided below.

                                **1. Soil pH**
                                - Current: {curPH}
                                - Target Range: {cropData.MinPH} – {cropData.MaxPH}
                                - Literature Context: {cropData.PHContext}

                                **2. Soil Moisture**
                                - Current: {curMoisture}%
                                - Target Range: {cropData.MinMoisture}% – {cropData.MaxMoisture}%
                                - Literature Context: {cropData.MoistureContext}

                                **3. Nitrogen (N)**
                                - Current: {curN} mg/kg
                                - Target Range: {cropData.MinNitrogen} – {cropData.MaxNitrogen} ppm
                                - Literature Context: {cropData.NitrogenContext}

                                **4. Phosphorus (P)**
                                - Current: {curP} mg/kg
                                - Target Range: {cropData.MinPhosphorus} – {cropData.MaxPhosphorus} ppm
                                - Literature Context: {cropData.PhosphorusContext}

                                **5. Potassium (K)**
                                - Current: {curK} mg/kg
                                - Target Range: {cropData.MinPotassium} – {cropData.MaxPotassium}
                                - Literature Context: {cropData.PotassiumContext}

                                **6. Soil Temperature**
                                - Current: {curTemp} °C
                                - Target Range: {cropData.MinSoilTemp} – {cropData.MaxSoilTemp} °C
                                - Literature Context: {cropData.SoilTempContext}

                                Provide a concise, highly professional, bulleted strategy report containing:
                                1. **Health Risk Analysis**: Assess immediate stress factors based on these numbers versus the literature limits.
                                2. **Actionable Mitigation Strategies**: Specific step-by-step corrections for soil adjustments.
                                3. **Pro Agronomy Tip**: Expert advice aligned with this crop's literature context.

                                CRITICAL: Do not use LaTeX formatting, markdown math symbols, or dollar signs ($). Use plain text only.
                                ";

            var response = await _client.Models.GenerateContentAsync(
              model: "gemini-3.8-flash",
              contents: prompt
          );

            return response.Candidates?[0]?.Content?.Parts?[0]?.Text ?? "Unable to generate strategy.";
        }
    }
}