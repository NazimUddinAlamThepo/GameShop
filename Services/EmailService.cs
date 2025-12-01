using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using TechHub.Models;

namespace TechHub.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> emailSettings, ApplicationDbContext context, ILogger<EmailService> logger)
        {
            _emailSettings = emailSettings.Value;
            _context = context;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string message)
        {
            try
            {
                using var client = new SmtpClient(_emailSettings.SmtpServer, _emailSettings.Port)
                {
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_emailSettings.Username, _emailSettings.Password),
                    EnableSsl = _emailSettings.EnableSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_emailSettings.FromEmail, _emailSettings.FromName),
                    Subject = subject,
                    Body = message,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(toEmail);

                await client.SendMailAsync(mailMessage);
                _logger.LogInformation($"Email sent successfully to {toEmail}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToEmail}. SMTP Server: {SmtpServer}:{Port}, SSL: {EnableSsl}, Username: {Username}", 
                    toEmail, _emailSettings.SmtpServer, _emailSettings.Port, _emailSettings.EnableSsl, _emailSettings.Username);
                throw;
            }
        }

        public async Task SendBulkEmailAsync(IEnumerable<string> toEmails, string subject, string message)
        {
            // Use limited concurrency to avoid opening many SMTP connections simultaneously.
            var emailList = toEmails.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().ToList();
            const int maxDegreeOfParallelism = 5;

            var semaphore = new SemaphoreSlim(maxDegreeOfParallelism);
            var sendTasks = new List<Task>();

            foreach (var email in emailList)
            {
                await semaphore.WaitAsync();
                sendTasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        await SendEmailAsync(email, subject, message);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send email to {Email}", email);
                        // swallow individual exceptions to allow others to proceed
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            await Task.WhenAll(sendTasks);
        }

        public async Task SendTierGroupEmailAsync(UserTier tier, string subject, string message)
        {
            var users = await _context.Users
                .Include(u => u.SalesHistory)
                .Where(u => !u.IsOwner)
                .ToListAsync();

            var tierUsers = users.Where(u => u.UserTier == tier).Select(u => u.Email).Where(e => !string.IsNullOrEmpty(e));
            
            if (tierUsers.Any())
            {
                await SendBulkEmailAsync(tierUsers!, subject, message);
            }
        }

        public async Task SendToAllUsersEmailAsync(string subject, string message)
        {
            var userEmails = await _context.Users
                .Where(u => !u.IsOwner && !string.IsNullOrEmpty(u.Email))
                .Select(u => u.Email)
                .ToListAsync();

            if (userEmails.Any())
            {
                await SendBulkEmailAsync(userEmails!, subject, message);
            }
        }

        public async Task SendDomainEmailAsync(string domain, string subject, string message)
        {
            if (string.IsNullOrWhiteSpace(domain)) return;

            var normalized = domain.Trim().ToLowerInvariant();
            var userEmails = await _context.Users
                .Where(u => !u.IsOwner && !string.IsNullOrEmpty(u.Email) && u.Email.ToLower().EndsWith("@" + normalized))
                .Select(u => u.Email!)
                .ToListAsync();

            if (userEmails.Any())
            {
                await SendBulkEmailAsync(userEmails, subject, message);
            }
        }
    }

    public class EmailSettings
    {
        public string SmtpServer { get; set; } = string.Empty;
        public int Port { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public bool EnableSsl { get; set; } = true;
    }
}