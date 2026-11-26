using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace DemoMVC.Services;

public class SmtpEmailSender : IAppEmailSender
{
    private readonly EmailSettings _settings;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> settings,
        IWebHostEnvironment environment,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = settings.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendAsync(string email, string subject, string htmlMessage)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host))
        {
            if (!_environment.IsDevelopment())
            {
                throw new InvalidOperationException("Chưa cấu hình SMTP trong mục Email.");
            }

            _logger.LogWarning(
                "SMTP chưa cấu hình. Email xác thực gửi đến {Email}; nội dung: {Message}",
                email,
                htmlMessage);
            return;
        }

        using var message = new MailMessage(_settings.From, email, subject, htmlMessage)
        {
            IsBodyHtml = true
        };
        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl
        };
        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
        }

        await client.SendMailAsync(message);
    }
}
