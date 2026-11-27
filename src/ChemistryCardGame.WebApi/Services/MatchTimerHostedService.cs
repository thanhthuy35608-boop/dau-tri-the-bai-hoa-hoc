using ChemistryCardGame.Application.Services;

namespace ChemistryCardGame.WebApi.Services;

public sealed class MatchTimerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MatchTimerHostedService> _logger;

    public MatchTimerHostedService(IServiceScopeFactory scopeFactory, ILogger<MatchTimerHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var mmService = scope.ServiceProvider.GetRequiredService<RoomAndMatchmakingService>();
                var matchService = scope.ServiceProvider.GetRequiredService<MatchApplicationService>();

                await mmService.TryProcessMatchmakingQueueAsync(stoppingToken);
                await matchService.TickAllActiveMatchesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MatchTimerHostedService tick.");
            }
        }
    }
}
