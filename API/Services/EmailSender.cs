using System.Net;
using System.Net.Mail;

namespace API.Services;

/// <summary>Set Smtp:Host, Port, User, Password and From. In development everything lands in Mailpit, see compose.yml.</summary>
public class EmailSender(IConfiguration config, ILogger<EmailSender> logger)
{
    /// <summary>Doesn't wait for the mail server: that would be slow, and would tell a stranger which addresses have accounts.</summary>
    // ponytail: an email is lost when the server is down, people can ask for another one
    public void Send(string address, string subject, string text) => _ = Task.Run(async () =>
    {
        try
        {
            var smtp = config.GetSection("Smtp");
            using var client = new SmtpClient(smtp["Host"] ?? throw new InvalidOperationException("Smtp:Host is not configured"), smtp.GetValue("Port", 587))
            {
                EnableSsl = true,
                Credentials = smtp["User"] is { Length: > 0 } user ? new NetworkCredential(user, smtp["Password"]) : null
            };
            // Mailpit has no certificate, and what stays on this computer can't be overheard
            client.EnableSsl = client.Host != "localhost";
            await client.SendMailAsync(smtp["From"]!, address, subject, text);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send an email");
        }
    });
}
