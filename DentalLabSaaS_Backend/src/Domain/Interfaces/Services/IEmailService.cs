using System.Threading.Tasks;

namespace Domain.Interfaces.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body, bool isHtml = false);
        Task SendEmailToMultipleAsync(string[] to, string subject, string body, bool isHtml = false);
    }
}