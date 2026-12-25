
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;

namespace ShamsTech.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;

    public SmtpEmailSender(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string email,
        string subject,
        string htmlMessage)
    {
        var message = new MimeMessage();

        string fromEmail = _configuration["EmailSettings:FromEmail"]!;
        string fromName = _configuration["EmailSettings:FromName"]!;

        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlMessage
        }.ToMessageBody();

        using var client = new SmtpClient();

        await client.ConnectAsync(
            _configuration["EmailSettings:Host"],
            int.Parse(_configuration["EmailSettings:Port"]!),
            SecureSocketOptions.StartTls
        );

        await client.AuthenticateAsync(
            _configuration["EmailSettings:UserName"],
            _configuration["EmailSettings:Password"]
        );

        await client.SendAsync(message);

        await client.DisconnectAsync(true);
    }
}
