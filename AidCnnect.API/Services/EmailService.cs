using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AidConnect.API.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IConfiguration configuration,
            ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string message)
        {
            var senderName = _configuration["EmailSettings:SenderName"]
                ?? throw new InvalidOperationException("Sender name is missing.");

            var senderEmail = _configuration["EmailSettings:SenderEmail"]
                ?? throw new InvalidOperationException("Sender email is missing.");

            var host = _configuration["EmailSettings:SmtpServer"]
                ?? throw new InvalidOperationException("SMTP server is missing.");

            var username = _configuration["EmailSettings:Username"]
                ?? throw new InvalidOperationException("Email username is missing.");

            var password = _configuration["EmailSettings:AppPassword"]
                ?? throw new InvalidOperationException("App password is missing.");

            var port = int.Parse(_configuration["EmailSettings:Port"] ?? "587");

            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(senderName, senderEmail));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;

            email.Body = new TextPart("plain")
            {
                Text = message
            };

            using var smtp = new SmtpClient();

            try
            {
                await smtp.ConnectAsync(
                    host, port, SecureSocketOptions.StartTls);

                await smtp.AuthenticateAsync(username, password);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                _logger.LogInformation(
                    "Email sent successfully to {Email}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to send email to {Email}", toEmail);
                throw;
            }
        }
    }
}