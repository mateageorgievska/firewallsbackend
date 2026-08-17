using Models;
using Models.Interfaces;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Net.Mail;

public class EmailClient : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailClient> _logger;

    public EmailClient(IConfiguration configuration, ILogger<EmailClient> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<JObject> SendEmailAsync(EmailRequestDto request)
    {
        try
        {
            var to = request.To?.FirstOrDefault();
            if (to == null || string.IsNullOrEmpty(to.Email))
                throw new Exception("No recipient specified");

            var msg = new MailMessage(_configuration["Mail:Sender"], to.Email)
            {
                Subject = request.Subject,
                Body = request.HtmlContent ?? request.TextContent,
                IsBodyHtml = !string.IsNullOrEmpty(request.HtmlContent)
            };

            var client = new SmtpClient(
                _configuration["Mail:Server"],
                int.Parse(_configuration["Mail:Port"]))
            {
                UseDefaultCredentials = false,
                EnableSsl = bool.Parse(_configuration["Mail:EnableSsl"]),
                Credentials = new NetworkCredential(
                    _configuration["Mail:Sender"],
                    _configuration["Mail:MailSenderPassword"]),
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            await client.SendMailAsync(msg);
            client.Dispose();

            return new JObject { ["sent"] = true, ["to"] = to.Email };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {email}", request.To?.FirstOrDefault()?.Email);
            throw;
        }
    }
}