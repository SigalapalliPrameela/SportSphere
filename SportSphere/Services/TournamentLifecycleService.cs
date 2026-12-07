
using Microsoft.EntityFrameworkCore;
using SportSphere.Data;
using SportSphere.Models;

namespace SportSphere.Services
{
    public class TournamentLifecycleService
    {
        private readonly SportSphereContext _context;
        private readonly ILogger<TournamentLifecycleService> _logger;

        public TournamentLifecycleService(
            SportSphereContext context,
            ILogger<TournamentLifecycleService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> TryCompleteTournamentAsync(int tournamentId)
        {
            if (tournamentId <= 0)
                return false;

            var tournament = await _context.Tournaments
                .AsNoTracking()
                .Where(t =>
                    t.Id == tournamentId &&
                    t.Status == TournamentStatus.InProgress)
                .Select(t => new
                {
                    t.Id,
                    t.EndDate
                })
                .FirstOrDefaultAsync();

            if (tournament == null)
                return false;

            // The tournament's final date must have passed.
            if (tournament.EndDate.Date >= DateTime.Today)
                return false;

            var matchStatuses = await _context.Matches
                .AsNoTracking()
                .Where(m => m.TournamentId == tournamentId)
                .Select(m => m.Status)
                .ToListAsync();

            // Do not complete tournaments without matches.
            if (matchStatuses.Count == 0)
                return false;

            bool allMatchesResolved = matchStatuses.All(status =>
                status == MatchStatus.Completed ||
                status == MatchStatus.Cancelled);

            if (!allMatchesResolved)
                return false;

            // Conditional update protects against competing calls.
            int updatedRows = await _context.Tournaments
                .Where(t =>
                    t.Id == tournamentId &&
                    t.Status == TournamentStatus.InProgress)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        t => t.Status,
                        TournamentStatus.Completed));

            if (updatedRows == 0)
                return false;

            _logger.LogInformation(
                "Tournament {TournamentId} was automatically completed.",
                tournamentId);

            return true;
        }
    }
}
