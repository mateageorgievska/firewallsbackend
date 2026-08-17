using Newtonsoft.Json.Linq;

namespace Models.Interfaces
{
    public interface IEmailService
    {
        Task<JObject> SendEmailAsync(EmailRequestDto request);
    }
}
