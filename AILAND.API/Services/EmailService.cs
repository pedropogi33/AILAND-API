using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AILAND.API.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendOtpAsync(
            string recipientEmail,
            string otp)
        {
            string sender = _configuration[
                "EmailSettings:SenderEmail"] ?? "";

            string password = _configuration[
                "EmailSettings:AppPassword"] ?? "";

            if (string.IsNullOrWhiteSpace(sender) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email sender configuration is missing.");
            }

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress("AILAND", sender));

            message.To.Add(
                MailboxAddress.Parse(recipientEmail));

            message.Subject = "AILAND Email Verification";

            message.Body = new BodyBuilder
            {
                HtmlBody = $@"
                    <div style='font-family:Arial,sans-serif'>
                        <h2>Welcome to AILAND</h2>
                        <p>Your email verification code is:</p>
                        <h1 style='letter-spacing:6px'>{otp}</h1>
                        <p>This code expires in 10 minutes.</p>
                        <p>If you did not register, ignore this email.</p>
                    </div>",
                TextBody =
                    $"Your AILAND verification code is {otp}. " +
                    "It expires in 10 minutes."
            }.ToMessageBody();

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                "smtp.gmail.com",
                587,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(sender, password);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }

        public async Task ForgotPassSendOtpAsync(
           string recipientEmail,
           string otp)
        {
            string sender = _configuration[
                "EmailSettings:SenderEmail"] ?? "";

            string password = _configuration[
                "EmailSettings:AppPassword"] ?? "";

            if (string.IsNullOrWhiteSpace(sender) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email sender configuration is missing.");
            }

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress("AILAND", sender));

            message.To.Add(
                MailboxAddress.Parse(recipientEmail));

            message.Subject = "AILAND Password Reset";

            message.Body = new BodyBuilder
            {
                HtmlBody = $@"
                    <div style='font-family:Arial,sans-serif'>
                        <h2>AILAND Reset Password</h2>
                        <p>Your email OTP code for password reset is:</p>
                        <h1 style='letter-spacing:6px'>{otp}</h1>
                        <p>This code expires in 10 minutes.</p>
                        <p>If you did not register, ignore this email.</p>
                    </div>",
                TextBody =
                    $"Your AILAND Reset Password code is {otp}. " +
                    "It expires in 10 minutes."
            }.ToMessageBody();

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                "smtp.gmail.com",
                587,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(sender, password);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }
    }
}