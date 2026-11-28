using CoopWallet.Application.Abstractions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CoopWallet.Infrastructure.Services;

public class SmtpOptions
{
    public const string Section = "Smtp";
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "no-reply@coopwallet.local";
    public string FromName { get; set; } = "CoopWallet - Cooperativa La Esperanza";
    public bool Enabled => !string.IsNullOrWhiteSpace(Host);
}

/// <summary>Envía correos por SMTP (Gmail con contraseña de aplicación, Brevo, etc.).
/// Si no hay SMTP configurado, escribe el correo en el log (útil en desarrollo para ver los códigos OTP).</summary>
public class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly SmtpOptions _o = options.Value;

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (!_o.Enabled)
        {
            var texto = System.Text.RegularExpressions.Regex.Replace(htmlBody, "<[^>]+>", " ");
            texto = System.Text.RegularExpressions.Regex.Replace(texto, @"\s+", " ").Trim();
            logger.LogWarning("[EMAIL-DEV] Para: {To} | Asunto: {Subject} | {Body}", to, subject, texto);
            return;
        }

        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(_o.FromName, _o.From));
        msg.To.Add(MailboxAddress.Parse(to));
        msg.Subject = subject;
        msg.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_o.Host, _o.Port, _o.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
        if (!string.IsNullOrEmpty(_o.User)) await client.AuthenticateAsync(_o.User, _o.Password, ct);
        await client.SendAsync(msg, ct);
        await client.DisconnectAsync(true, ct);
    }
}
