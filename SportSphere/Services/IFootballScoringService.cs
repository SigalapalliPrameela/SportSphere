
using SportSphere.ViewModels;

namespace SportSphere.Services
{
    public interface IFootballScoringService
    {
        Task<(bool Success, string Message)> RecordEventAsync(
            FootballEventInputModel model,
            string officialUserId);

        Task<(bool Success, string Message)> FinalizeMatchAsync(
            int matchId,
            string officialUserId);
    }
}
