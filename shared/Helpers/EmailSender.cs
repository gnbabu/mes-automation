using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Net;
using System.Net.Mail;

namespace Shared.Helpers;

public sealed class EmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public EmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(
        string htmlBody,
        string to,
        string subject,
        CancellationToken ct)
    {

        if (_options.DisableEmailSend)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(htmlBody))
            throw new ArgumentException("Email body cannot be empty", nameof(htmlBody));

        if (string.IsNullOrWhiteSpace(to))
            throw new ArgumentException("Recipient address is required", nameof(to));

        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Email subject is required", nameof(subject));

        using var message = new MailMessage
        {
            From = new MailAddress(
                _options.FromAddress,
                _options.FromDisplayName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };

        // Support comma / semicolon separated recipients (legacy parity)
        foreach (var address in to.Split(
            new[] { ',', ';' },
            StringSplitOptions.RemoveEmptyEntries))
        {
            message.To.Add(address.Trim());
        }

        using var client = new SmtpClient(
            _options.SmtpHost,
            _options.SmtpPort)
        {
            EnableSsl = _options.EnableSsl,
            UseDefaultCredentials = _options.UseDefaultCredentials
        };

        // Optional SMTP authentication (legacy-compatible)
        if (!_options.UseDefaultCredentials &&
            !string.IsNullOrWhiteSpace(_options.Username) &&
            !string.IsNullOrWhiteSpace(_options.Password))
        {
            client.Credentials = new NetworkCredential(
                _options.Username,
                _options.Password);
        }

        await client.SendMailAsync(message, ct);
    }
}