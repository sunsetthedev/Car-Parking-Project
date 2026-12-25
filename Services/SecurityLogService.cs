
using SmartPark.Data;
using SmartPark.Models;

namespace SmartPark.Services;

public class SecurityLogService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SecurityLogService(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(
        string action,
        string? description = null,
        string? userId = null,
        string? userName = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;

        var log = new SecurityLog
        {
            UserId = userId ?? httpContext?.User
                .FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,

            UserName = userName ?? httpContext?.User.Identity?.Name,

            Action = action,
            Description = description,

            CreatedAt = DateTime.UtcNow
        };

        _context.SecurityLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
