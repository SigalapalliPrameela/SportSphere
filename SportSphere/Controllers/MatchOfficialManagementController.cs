
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text.Encodings.Web;
using SportSphere.Services;
using SportSphere.ViewModels;

namespace SportSphere.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MatchOfficialManagementController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<MatchOfficialManagementController> _logger;

        public MatchOfficialManagementController(
            UserManager<IdentityUser> userManager,
            IEmailSender emailSender,
            ILogger<MatchOfficialManagementController> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _logger = logger;
        }

        // GET: MatchOfficialManagement/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: MatchOfficialManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            MatchOfficialCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            // Check whether this email already belongs to an account.
            var existingUser =
                await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "An account with this email already exists.");

                return View(model);
            }

            // Create an account without assigning a password.
            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = false
            };

            var createResult = await _userManager.CreateAsync(user);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            // Only the server assigns the MatchOfficial role.
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "MatchOfficial");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            try
            {
                // Generate a secure Identity password-reset token.
                var token =
                    await _userManager.GeneratePasswordResetTokenAsync(user);

                // Build the absolute password-setup URL.
                var invitationUrl = Url.Action(
                    "SetPassword",
                    "Account",
                    new
                    {
                        userId = user.Id,
                        token = token
                    },
                    Request.Scheme);

                if (string.IsNullOrWhiteSpace(invitationUrl))
                {
                    throw new InvalidOperationException(
                        "Could not generate the invitation URL.");
                }

                var safeUrl = HtmlEncoder.Default.Encode(invitationUrl);

                var emailBody = $"""
                    <h2>Welcome to SportSphere!</h2>
                    <p>Your MatchOfficial account has been created.</p>
                    <p>Use the link below to set your password:</p>
                    <p>
                        <a href="{safeUrl}">
                            Set Your Password
                        </a>
                    </p>
                    <p>If you were not expecting this invitation,
                    please ignore this email.</p>
                    """;

                await _emailSender.SendEmailAsync(
                    email,
                    "SportSphere - MatchOfficial Account Invitation",
                    emailBody);

                TempData["SuccessMessage"] =
                    $"MatchOfficial invitation sent successfully to {email}.";

                return RedirectToAction(nameof(Create));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send MatchOfficial invitation to {Email}.",
                    email);

                // Remove the newly created account if invitation delivery fails.
                var deleteResult = await _userManager.DeleteAsync(user);

                if (!deleteResult.Succeeded)
                {
                    _logger.LogCritical(
                        "Could not remove the MatchOfficial account {UserId} " +
                        "after invitation delivery failed.",
                        user.Id);
                }

                TempData["ErrorMessage"] =
                    "The invitation could not be sent. " +
                    "Please check the email configuration and try again.";

                return RedirectToAction(nameof(Create));
            }
        }
    }
}
