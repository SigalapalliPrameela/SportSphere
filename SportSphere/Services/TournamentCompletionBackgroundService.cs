
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;

namespace SportSphere.Services
{
    public class TournamentCompletionBackgroundService
        : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TournamentCompletionBackgroundService> _logger;

        public TournamentCompletionBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<TournamentCompletionBackgroundService> logger)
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
                    await CheckExpiredTournamentsAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error while checking expired tournaments.");
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromHours(1),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task CheckExpiredTournamentsAsync(
            CancellationToken stoppingToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider
                .GetRequiredService<SportSphereContext>();

            var lifecycleService = scope.ServiceProvider
                .GetRequiredService<TournamentLifecycleService>();

            var today = DateTime.Today;

            var expiredTournamentIds = await context.Tournaments
                .AsNoTracking()
                .Where(t =>
                    t.Status == TournamentStatus.InProgress &&
                    t.EndDate < today)
                .Select(t => t.Id)
                .ToListAsync(stoppingToken);

            foreach (var tournamentId in expiredTournamentIds)
            {
                stoppingToken.ThrowIfCancellationRequested();

                try
                {
                    await lifecycleService.TryCompleteTournamentAsync(
                        tournamentId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Unable to complete tournament {TournamentId}.",
                        tournamentId);
                }
            }
        }
    }
}
