
namespace SportSphere.ViewModels
{
    public class AdminUserViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public List<string> CurrentRoles { get; set; } = new();
    }
}
