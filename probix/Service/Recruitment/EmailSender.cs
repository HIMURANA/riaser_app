using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ProBix.Service.Recruitment
{
    public record MailAttachment(string FileName, byte[] Bytes, string ContentType = "application/pdf");

    public interface IEmailSender
    {
        bool IsConfigured { get; }

        /// Sends a plain-text email. Returns (true, null) on success or (false, reason). Never throws.
        Task<(bool Ok, string? Error)> SendAsync(string toAddress, string? toName, string subject, string body, string? replyToAddress, string? replyToName, MailAttachment? attachment = null);
    }

    /// SMTP sender (MailKit). Configure under "Smtp": Host, Port, UseSsl, User, Password, FromEmail, FromName.
    /// Keep the password out of appsettings.json (user-secrets / environment variable Smtp__Password).
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IConfiguration config, ILogger<EmailSender> logger)
        {
            _config = config;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_config["Smtp:Host"]) && !string.IsNullOrWhiteSpace(_config["Smtp:FromEmail"]);

        public async Task<(bool Ok, string? Error)> SendAsync(string toAddress, string? toName, string subject, string body, string? replyToAddress, string? replyToName, MailAttachment? attachment = null)
        {
            if (!IsConfigured) return (false, "Email sending is not configured (Smtp settings missing).");

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_config["Smtp:FromName"] ?? "", _config["Smtp:FromEmail"]));
                message.To.Add(new MailboxAddress(toName ?? "", toAddress));
                if (!string.IsNullOrWhiteSpace(replyToAddress))
                    message.ReplyTo.Add(new MailboxAddress(replyToName ?? "", replyToAddress));
                message.Subject = subject;
                var builder = new BodyBuilder { TextBody = body };
                if (attachment != null) builder.Attachments.Add(attachment.FileName, attachment.Bytes, ContentType.Parse(attachment.ContentType));
                message.Body = builder.ToMessageBody();

                var port = int.TryParse(_config["Smtp:Port"], out var p) ? p : 587;
                var useSsl = bool.TryParse(_config["Smtp:UseSsl"], out var ssl) ? ssl : port == 465;

                using var client = new SmtpClient();
                client.Timeout = 30_000;
                await client.ConnectAsync(_config["Smtp:Host"], port, useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);

                var user = _config["Smtp:User"];
                if (!string.IsNullOrWhiteSpace(user))
                    await client.AuthenticateAsync(user, _config["Smtp:Password"]);

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Sending candidate email failed");
                return (false, ex.Message.Length > 500 ? ex.Message[..500] : ex.Message);
            }
        }
    }
}
