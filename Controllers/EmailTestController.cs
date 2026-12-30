
using Microsoft.AspNetCore.Authorization;
using SmartPark.Models;
using Microsoft.AspNetCore.Mvc;
using SmartPark.Services;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.EmailLogView)]
public class EmailTestController : Controller
{
    private readonly EmailService _emailService;

    public EmailTestController(EmailService emailService)
    {
        _emailService = emailService;
    }

    public async Task<IActionResult> Send()
    {
        var result = await _emailService.SendEmailAsync(
            "test@example.com",
            "SmartPark Email Test",
            "<h2>SmartPark Email Service is working!</h2><p>Fake email test successful.</p>"
        );

        if (result)
        {
            return Content(
                "SUCCESS: Fake email test completed! No real email was sent."
            );
        }

        return Content("FAILED: Fake email test failed.");
    }
}
