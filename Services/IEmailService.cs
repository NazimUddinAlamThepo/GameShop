using TechHub.Models;

namespace TechHub.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string message);
        Task SendBulkEmailAsync(IEnumerable<string> toEmails, string subject, string message);
        Task SendTierGroupEmailAsync(UserTier tier, string subject, string message);
        Task SendToAllUsersEmailAsync(string subject, string message);
        Task SendDomainEmailAsync(string domain, string subject, string message);
    }
}