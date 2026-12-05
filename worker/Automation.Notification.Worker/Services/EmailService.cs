using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Options;

using System.Net;
using System.Net.Mail;

namespace Automation.Notification.Worker.Services
{
    public class EmailService
        : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> options,
            ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(
            string recipientEmail,
            string subject,
            string body)
        {
            using var client =
                new SmtpClient(
                    _settings.Host,
                    _settings.Port);

            client.EnableSsl =
                _settings.EnableSsl;

            client.UseDefaultCredentials =
                _settings.UseDefaultCredentials;

            if (!_settings.UseDefaultCredentials &&
                !string.IsNullOrWhiteSpace(_settings.Username))
            {
                client.Credentials =
                    new NetworkCredential(
                        _settings.Username,
                        _settings.Password);
            }

            using var message =
                new MailMessage();

            message.From =
                new MailAddress(
                    _settings.FromAddress,
                    _settings.FromName);

            message.To.Add(
                recipientEmail);

            message.Subject =
                subject;

            message.Body =
                body;

            message.IsBodyHtml =
                true;

            await client.SendMailAsync(
                message);

            _logger.LogInformation(
                "Email sent to {Recipient}",
                recipientEmail);
        }
    }
}