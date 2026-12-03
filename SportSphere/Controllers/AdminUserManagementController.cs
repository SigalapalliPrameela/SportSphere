
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SportSphere.ViewModels;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminUserManagementController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;

        public AdminUserManagementController(
            UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        // Display registered users and their roles
        public async Task<IActionResult> Index()
        {
            var users = _userManager.Users.ToList();

            var userViewModels = new List<AdminUserViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userViewModels.Add(new AdminUserViewModel
                {
                    UserId = user.Id,
                    Email = user.Email ?? string.Empty,
                    CurrentRoles = roles.ToList()
                });
            }

            return View(userViewModels);
        }

        // Promote an existing NormalUser to Admin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromoteToAdmin(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return BadRequest();

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Admin"))
            {
                TempData["ErrorMessage"] = "This user is already an Admin.";
                return RedirectToAction(nameof(Index));
            }

            if (!roles.Contains("NormalUser"))
            {
                TempData["ErrorMessage"] =
                    "Only NormalUsers can be promoted through this operation.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.AddToRoleAsync(user, "Admin");

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    $"{user.Email} has been promoted to Admin.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
