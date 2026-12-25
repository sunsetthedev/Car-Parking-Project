
using Microsoft.Extensions.Logging;
using SmartPark.Data;
using SmartPark.Models;

namespace SmartPark.Services;

public class EmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly ApplicationDbContext _context;

    public EmailService(
        ILogger<EmailService> logger,
        ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<bool> SendEmailAsync(
        string recipientEmail,
        string subject,
        string body)
    {
        var emailLog = new EmailLog
        {
            EmailType = "Test",
            RecipientEmail = recipientEmail,
            Subject = subject,
            EmailStatus = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            // Fake email testing (no real email sent)
            _logger.LogInformation("===== FAKE EMAIL TEST =====");
            _logger.LogInformation("To: {RecipientEmail}", recipientEmail);
            _logger.LogInformation("Subject: {Subject}", subject);
            _logger.LogInformation("Body: {Body}", body);

            emailLog.EmailStatus = "Sent";
            emailLog.SentAt = DateTime.UtcNow;

            _context.EmailLogs.Add(emailLog);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Fake email log saved successfully.");

            return true;
        }
        catch (Exception ex)
        {
            emailLog.EmailStatus = "Failed";
            emailLog.ErrorMessage = ex.Message;

            _logger.LogError(
                ex,
                "Failed to save email log for {RecipientEmail}",
                recipientEmail);

            try
            {
                _context.EmailLogs.Add(emailLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception logEx)
            {
                _logger.LogError(
                    logEx,
                    "Unable to save failed email log.");
            }

            return false;
        }
    }
}
