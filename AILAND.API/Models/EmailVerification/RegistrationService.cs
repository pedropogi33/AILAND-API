using AILAND.API.Helpers;
using AILAND.API.Models.Registration;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AILAND.API.Services
{
    public class RegistrationService
    {
        private readonly IConfiguration _configuration;
        private readonly EncryptionService _encryptionService;

        public RegistrationService(IConfiguration configuration, EncryptionService encryptionService)
        {
            _configuration = configuration;
            _encryptionService = encryptionService;
        }

        private string ConnectionString =>
            _configuration.GetConnectionString("AilandConnection")
            ?? throw new InvalidOperationException("Connection string 'AilandConnection' is missing.");

        public async Task<(bool Success, string Message)> RegisterInitialUserAsync(CreateRegistrationRequest request)
        {
            using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync();

            using var command = new SqlCommand("dbo.sp_RegisterUser", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.Add("@DeviceID", SqlDbType.NVarChar, 100).Value = (object?)request.DeviceID ?? DBNull.Value;
            command.Parameters.Add("@FirstName", SqlDbType.NVarChar, 50).Value = request.FirstName.Trim();
            command.Parameters.Add("@MiddleName", SqlDbType.NVarChar, 50).Value = (object?)request.MiddleName ?? DBNull.Value;
            command.Parameters.Add("@LastName", SqlDbType.NVarChar, 50).Value = request.LastName.Trim();
            command.Parameters.Add("@Email", SqlDbType.NVarChar, 50).Value = request.Email.Trim().ToLowerInvariant();
            command.Parameters.Add("@ContactNo", SqlDbType.NChar, 15).Value = (object?)request.ContactNo ?? DBNull.Value;
            command.Parameters.Add("@Address", SqlDbType.NVarChar, 50).Value = (object?)request.Address ?? DBNull.Value;
            command.Parameters.Add("@Position", SqlDbType.NVarChar, 50).Value = (object?)request.Position ?? "User";
            command.Parameters.Add("@Username", SqlDbType.NChar, 15).Value = request.Username.Trim();
           string encryptedPassword = _encryptionService.Encrypt(request.Password);
            command.Parameters.Add("@Password", SqlDbType.NVarChar, 500).Value = encryptedPassword;
            command.Parameters.Add("@ProfilePicture", SqlDbType.NVarChar, 100).Value = (object?)request.ProfilePicture ?? "default.png";
            command.Parameters.Add("@IsEmailVerified", SqlDbType.Bit).Value = false;
            command.Parameters.Add("@EmailOTPHash", SqlDbType.VarChar, 64).Value = DBNull.Value;
            command.Parameters.Add("@EmailOTPExpiry", SqlDbType.DateTime2).Value = DBNull.Value;
            command.Parameters.Add("@EmailOTPAttempts", SqlDbType.Int).Value = 0;
            command.Parameters.Add("@EmailOTPLastSentAt", SqlDbType.DateTime2).Value = DBNull.Value;

            try
            {
                await command.ExecuteNonQueryAsync();
                return (true, "Initial registration successful.");
            }
            catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
            {
                // Catches custom THROW errors from your stored procedure (Username/Email already exists)
                return (false, ex.Message);
            }
        }
    }
}