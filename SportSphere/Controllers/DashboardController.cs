
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportSphere.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction(nameof(AdminDashboard));

            if (User.IsInRole("ClubManager"))
                return RedirectToAction(nameof(ClubManagerDashboard));

            if (User.IsInRole("MatchOfficial"))
                return RedirectToAction(nameof(MatchOfficialDashboard));

            if (User.IsInRole("NormalUser"))
                return RedirectToAction(nameof(NormalUserDashboard));

            return Forbid();
        }

        [Authorize(Roles = "Admin")]
        public IActionResult AdminDashboard()
        {
            return View();
        }

        [Authorize(Roles = "ClubManager")]
        public IActionResult ClubManagerDashboard()
        {
            return View();
        }

        [Authorize(Roles = "MatchOfficial")]
        public IActionResult MatchOfficialDashboard()
        {
            return View();
        }

        [Authorize(Roles = "NormalUser")]
        public IActionResult NormalUserDashboard()
        {
            return View();
        }
    }
}
