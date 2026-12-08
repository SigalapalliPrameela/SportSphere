using SportSphere.ViewModels;
//using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Model;
namespace SportSphere.Services
{
    public interface IFootballEventValidationService
    {
        Task<IReadOnlyList<string>> ValidateAsync(FootballEventInputModel model);
    }
    //It defines a contract for validating football events.
}
