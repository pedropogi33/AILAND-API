
using System.Data;
using System.Security.Cryptography;
using AILAND.API.Helpers;
using AILAND.API.Models.EmailVerification;
using Microsoft.Data.SqlClient;
using AILAND.API.Services;

public sealed class EmailVerificationService
{
    private readonly IConfiguration _configuration;
    private readonly EmailService _emailService;
    private readonly EncryptionService _encryptionService;

    public EmailVerificationService(IConfiguration configuration, EmailService emailService, EncryptionService encryptionService)
    {
        _configuration = configuration;
        _emailService = emailService;
        _encryptionService = encryptionService;
    }

    private string ConnectionString =>_configuration.GetConnectionString("AilandConnection")?? throw new InvalidOperationException("Connection string 'AilandConnection' is missing.");

    public async Task<(bool Success, string Message, int StatusCode)>SendOtpAsync(SendOtpRequest request) 
    {
        string email = request.Email.Trim().ToLowerInvariant();

        string otp = OtpHelper.GenerateOtp();
        string otpHash = OtpHelper.HashOtp(otp);

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            DateTime? lastSentAt = null;
            bool userFound = false;
            bool isVerified = false;

            await using (var command = new SqlCommand(@"
SELECT TOP (1)
    IsEmailVerified,
    EmailOTPLastSentAt
FROM dbo.tbl_UserMaster WITH (UPDLOCK, HOLDLOCK)
WHERE LOWER(RTRIM(Email)) = @Email
  AND ISNULL(DeleteFlag, 0) = 0;",
                connection, transaction))
            {
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                    .Value = email;

                await using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    userFound = true;
                    isVerified = !reader.IsDBNull(0) &&
                        Convert.ToBoolean(reader.GetValue(0));

                    if (!reader.IsDBNull(1))
                        lastSentAt = reader.GetDateTime(1);
                }
            }

            if (!userFound)
            {
                await transaction.RollbackAsync();

                return (false,
                    "No registration record exists for this email.",
                    404);
            }

            if (isVerified)
            {
                await transaction.RollbackAsync();

                return (false,
                    "This email is already verified.",
                    409);
            }

            if (lastSentAt.HasValue &&
                DateTime.UtcNow < lastSentAt.Value.AddSeconds(60))
            {
                await transaction.RollbackAsync();

                return (false,
                    "Please wait 60 seconds before requesting another OTP.",
                    429);
            }

            await using (var update = new SqlCommand(@"
UPDATE dbo.tbl_UserMaster
SET EmailOTPHash = @OTPHash,
    EmailOTPExpiry = DATEADD(MINUTE, 10, GETUTCDATE()),
    EmailOTPAttempts = 0,
    EmailOTPLastSentAt = GETUTCDATE()
WHERE LOWER(RTRIM(Email)) = @Email
  AND ISNULL(DeleteFlag, 0) = 0
  AND ISNULL(IsEmailVerified, 0) = 0;",
                connection, transaction))
            {
                update.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                    .Value = email;

                update.Parameters.Add("@OTPHash", SqlDbType.VarChar, 64)
                    .Value = otpHash;

                int rows = await update.ExecuteNonQueryAsync();

                if (rows != 1)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "Unable to prepare email verification.",
                        409);
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        try
        {
            await _emailService.SendOtpAsync(email, otp);

            return (true, "OTP sent. Please check your email.", 200);
        }
        catch
        {
            await using var connection2 =
                new SqlConnection(ConnectionString);

            await connection2.OpenAsync();

            await using var invalidate = new SqlCommand(@"
UPDATE dbo.tbl_UserMaster
SET EmailOTPHash = NULL,
    EmailOTPExpiry = NULL
WHERE LOWER(RTRIM(Email)) = @Email
  AND EmailOTPHash = @OTPHash
  AND ISNULL(IsEmailVerified, 0) = 0;",
                connection2);

            invalidate.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                .Value = email;

            invalidate.Parameters.Add("@OTPHash", SqlDbType.VarChar, 64)
                .Value = otpHash;

            await invalidate.ExecuteNonQueryAsync();

            return (false,
                "Unable to send the verification email.",
                502);
        }
    }

    public async Task<(bool Success, string Message, int StatusCode)>VerifyOtpAsync(VerifyOtpRequest request)
    {
        string email = request.Email.Trim().ToLowerInvariant();
        string suppliedHash = OtpHelper.HashOtp(request.Otp);

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var transaction =
            (SqlTransaction)await connection.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            string? storedHash = null;
            DateTime? expiry = null;
            int attempts = 0;

            await using (var select = new SqlCommand(@"
SELECT EmailOTPHash,
       EmailOTPExpiry,
       ISNULL(EmailOTPAttempts, 0)
FROM dbo.tbl_UserMaster WITH (UPDLOCK, HOLDLOCK)
WHERE LOWER(RTRIM(Email)) = @Email
  AND ISNULL(DeleteFlag, 0) = 0
  AND ISNULL(IsEmailVerified, 0) = 0;",
                connection, transaction))
            {
                select.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                    .Value = email;

                await using var reader = await select.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    storedHash = reader.IsDBNull(0)
                        ? null
                        : reader.GetString(0).Trim();

                    expiry = reader.IsDBNull(1)
                        ? null
                        : reader.GetDateTime(1);

                    attempts = reader.GetInt32(2);
                }
            }

            if (storedHash == null ||
                expiry == null ||
                expiry.Value <= DateTime.UtcNow ||
                attempts >= 5)
            {
                await transaction.RollbackAsync();

                return (false,
                    "OTP is invalid or expired. Request a new OTP.",
                    400);
            }

            bool matches;

            try
            {
                matches = CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(storedHash),
                    Convert.FromHexString(suppliedHash));
            }
            catch (FormatException)
            {
                matches = false;
            }

            if (!matches)
            {
                await using var increment = new SqlCommand(@"
UPDATE dbo.tbl_UserMaster
SET EmailOTPAttempts = ISNULL(EmailOTPAttempts, 0) + 1
WHERE LOWER(RTRIM(Email)) = @Email
  AND ISNULL(DeleteFlag, 0) = 0
  AND ISNULL(IsEmailVerified, 0) = 0;",
                    connection, transaction);

                increment.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                    .Value = email;

                await increment.ExecuteNonQueryAsync();
                await transaction.CommitAsync();

                return (false, "Incorrect OTP.", 400);
            }

            await using (var verify = new SqlCommand(@"
UPDATE dbo.tbl_UserMaster
SET IsEmailVerified = 1,
    EmailOTPHash = NULL,
    EmailOTPExpiry = NULL,
    EmailOTPAttempts = 0,
    EmailOTPLastSentAt = NULL
WHERE LOWER(RTRIM(Email)) = @Email
  AND ISNULL(DeleteFlag, 0) = 0
  AND ISNULL(IsEmailVerified, 0) = 0;",
                connection, transaction))
            {
                verify.Parameters.Add("@Email", SqlDbType.NVarChar, 50)
                    .Value = email;

                int rows = await verify.ExecuteNonQueryAsync();

                if (rows != 1)
                {
                    await transaction.RollbackAsync();

                    return (false,
                        "Unable to complete email verification.",
                        409);
                }
            }

            await transaction.CommitAsync();

            return (true,
                "Email verified successfully.",
                200);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string Message, int StatusCode)> CreateInitialAccountAsync(CreateInitialAccountRequest request)
    {
        try
        {
            await using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand("sp_RegisterUser", connection)
            {
                CommandType = CommandType.StoredProcedure
            };

            command.Parameters.AddWithValue("@DeviceID", (object?)request.DeviceID ?? DBNull.Value);
            command.Parameters.AddWithValue("@FirstName", request.FirstName);
            command.Parameters.AddWithValue("@MiddleName", (object?)request.MiddleName ?? DBNull.Value);
            command.Parameters.AddWithValue("@LastName", request.LastName);
            command.Parameters.AddWithValue("@Email", request.Email.Trim().ToLowerInvariant());
            command.Parameters.AddWithValue("@ContactNo", (object?)request.ContactNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@Address", (object?)request.Address ?? DBNull.Value);
            command.Parameters.AddWithValue("@Position", (object?)request.Position ?? "User");
            command.Parameters.AddWithValue("@Username", request.Username);

            string encryptedPassword = _encryptionService.Encrypt(request.Password);
            command.Parameters.Add("@Password", SqlDbType.NVarChar, 500).Value = encryptedPassword;
            command.Parameters.AddWithValue("@ProfilePicture", (object?)request.ProfilePicture ?? "default.png");
            command.Parameters.AddWithValue("@IsEmailVerified", false);
            command.Parameters.AddWithValue("@EmailOTPHash", DBNull.Value);
            command.Parameters.AddWithValue("@EmailOTPExpiry", DBNull.Value);
            command.Parameters.AddWithValue("@EmailOTPAttempts", 0);
            command.Parameters.AddWithValue("@EmailOTPLastSentAt", DBNull.Value);

            await command.ExecuteNonQueryAsync();

            return (true, "Initial account created successfully.", 200);
        }
        catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
        {
            // Catches custom THROW errors from your stored procedure (e.g., username/email already exists)
            return (false, ex.Message, 409);
        }
        catch (Exception ex)
        {
            return (false, "An error occurred while creating the account: " + ex.Message, 500);
        }
    }
}
