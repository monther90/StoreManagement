using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using StoreManagement.Common.Options;

namespace StoreManagement.Services.Email;

/// <summary>
/// Sends transactional emails over SMTP using MailKit (supports Gmail STARTTLS/SSL, Ethereal, and local SMTP sinks).
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailSettings> options, ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
        _logger.LogInformation(
        "SMTP Configuration: Host={Host}, Port={Port}, Username={Username}",
        _settings.Host,
        _settings.Port,
        _settings.Username);    
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host))
        {
            throw new InvalidOperationException(
                "Email:Host is not configured. Configure SMTP settings in appsettings.Development.json and user-secrets.");
        }

        var fromAddress = string.IsNullOrWhiteSpace(_settings.FromEmail)
            ? _settings.Username
            : _settings.FromEmail;

        if (string.IsNullOrWhiteSpace(fromAddress))
        {
            throw new InvalidOperationException(
                "Email:FromEmail or Email:Username must be configured using 'dotnet user-secrets'.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, fromAddress.Trim()));
        message.To.Add(MailboxAddress.Parse(toEmail.Trim()));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        var socketOptions = !_settings.EnableSsl
            ? SecureSocketOptions.None
            : _settings.Port == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(_settings.Host.Trim(), _settings.Port, socketOptions, ct);

            if (!string.IsNullOrWhiteSpace(_settings.Username))
            {
                var password = _settings.Host.Contains("gmail.com", StringComparison.OrdinalIgnoreCase)
                    ? _settings.Password.Replace(" ", string.Empty)
                    : _settings.Password;

                await client.AuthenticateAsync(_settings.Username.Trim(), password, ct);
            }

            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (AuthenticationException ex)
        {
            _logger.LogError(ex, "SMTP authentication failed for user {Username} on {Host}:{Port}",
                _settings.Username, _settings.Host, _settings.Port);

            throw new InvalidOperationException(
                $"SMTP authentication failed ({ex.Message}). For Gmail, make sure Email:Password is a 16-character Google App Password (not your normal Gmail password).",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMTP send failed on {Host}:{Port}", _settings.Host, _settings.Port);
            var rootMessage = ex.InnerException is not null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
            throw new InvalidOperationException(rootMessage, ex);
        }
    }
}
