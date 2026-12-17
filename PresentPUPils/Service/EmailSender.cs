using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace PresentPUPils.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration configuration, ILogger<EmailSender> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        // Existing callers (including attendance warnings) keep the original
        // simulated-email behavior when SMTP has not been configured.
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            return SendEmailCoreAsync(email, subject, htmlMessage, requireDelivery: false);
        }

        // Account confirmation and password recovery must not claim to have
        // emailed a link when SMTP is not configured.
        public Task SendRequiredEmailAsync(string email, string subject, string htmlMessage)
        {
            return SendEmailCoreAsync(email, subject, htmlMessage, requireDelivery: true);
        }

        private async Task SendEmailCoreAsync(
            string email, string subject, string htmlMessage, bool requireDelivery)
        {
            var host = _configuration["EmailSettings:SmtpServer"];
            var portSetting = _configuration["EmailSettings:SmtpPort"];
            var port = int.TryParse(portSetting, out var parsedPort) ? parsedPort : 587;
            var senderEmail = _configuration["EmailSettings:SenderEmail"];
            var senderPassword = _configuration["EmailSettings:SenderPassword"];

            if (requireDelivery &&
                (string.IsNullOrWhiteSpace(host) ||
                 string.IsNullOrWhiteSpace(senderEmail) ||
                 string.IsNullOrWhiteSpace(senderPassword) ||
                 (!string.IsNullOrWhiteSpace(portSetting) && !int.TryParse(portSetting, out _)) ||
                 port < 1 || port > 65535))
            {
                _logger.LogWarning("SMTP settings are missing or invalid for an identity email.");
                throw new InvalidOperationException("Email service is not configured.");
            }

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(senderEmail))
            {
                _logger.LogWarning("SMTP settings are not configured. Simulated non-identity email.");
                return;
            }

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(senderEmail, senderPassword),
                EnableSsl = true
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, "Present PUPils Attendance Manager"),
                Subject = subject,
                Body = htmlMessage,
                IsBodyHtml = true
            };

            mailMessage.To.Add(email);
            await client.SendMailAsync(mailMessage);
        }
    }
}
