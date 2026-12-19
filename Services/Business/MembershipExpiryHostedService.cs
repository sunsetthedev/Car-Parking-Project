/*
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SmartPark.Services.Business;

public class MembershipExpiryHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MembershipExpiryHostedService> _logger;

    public MembershipExpiryHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<MembershipExpiryHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var service = scope.ServiceProvider
                    .GetRequiredService<MembershipExpiryService>();

                int count = await service.ExpireMembershipsAsync();

                if (count > 0)
                {
                    _logger.LogInformation(
                        "{Count} memberships expired.", count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Membership expiry check failed.");
            }

            await Task.Delay(
                TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
*/