using SportSphere.Models;
namespace SportSphere.ViewModels
{
    public class MatchListViewModel
    {

        public Match Match { get; set; } = null!;

        //Visible only to Admin
        public string? AssignedOfficialEmail { get; set; }

        //Visible to all authenticated users.
        public bool IsOfficialAssigned { get; set; }
    }
}
