using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SportSphere.ViewModels;
using System.Security.Claims;

namespace SportSphere.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        //constructor
        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [AllowAnonymous]
        public IActionResult MicrosoftLogin(string? returnUrl = null)
        {
            var redirectUrl = Url.Action(
                nameof(MicrosoftCallback),
                "Account",
                new { returnUrl });

            var properties = _signInManager.ConfigureExternalAuthenticationProperties(
                "Microsoft",
                redirectUrl!);

            return Challenge(properties, "Microsoft");
        }


        [AllowAnonymous]
        public async Task<IActionResult> MicrosoftCallback(string? returnUrl = null)
        {
            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                TempData["ErrorMessage"] = "Unable to retrieve Microsoft login information.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }

            if (result.IsLockedOut)
            {
                await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

                TempData["ErrorMessage"] = "Your account is temporarily locked.";
                return RedirectToAction(nameof(Login));
            }

            // Get the email claim supplied by Microsoft.
            var email = info.Principal.FindFirstValue(
                System.Security.Claims.ClaimTypes.Email)
                ?? info.Principal.FindFirstValue("email");

            if (string.IsNullOrWhiteSpace(email))
            {
                await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

                TempData["ErrorMessage"] =
                    "Microsoft did not provide an email address. Please use local registration.";

                return RedirectToAction(nameof(Login));
            }

            // Do not automatically link an existing local account.
            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

                TempData["ErrorMessage"] =
                    "An account with this email already exists. Please log in using your existing account.";

                return RedirectToAction(nameof(Login));
            }

            return RedirectToAction(
                nameof(ExternalLoginConfirmation),
                new { email, returnUrl });
        }

        [AllowAnonymous]
        public IActionResult ExternalLoginConfirmation(
    string email,
    string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            ViewData["ReturnUrl"] = returnUrl;

            return View(new ExternalLoginConfirmationViewModel
            {
                Email = email
            });
        }


        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExternalLoginConfirmation(
            ExternalLoginConfirmationViewModel model,
            string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            // Retrieve the Microsoft login information from the external cookie.
            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null || info.LoginProvider != "Microsoft")
            {
                TempData["ErrorMessage"] =
                    "Microsoft authentication information is unavailable.";

                return RedirectToAction(nameof(Login));
            }

            // Obtain the email from Microsoft's identity information.
            var providerEmail =
                info.Principal.FindFirstValue(
                    System.Security.Claims.ClaimTypes.Email)
                ?? info.Principal.FindFirstValue("email");

            // Do not trust an email submitted or modified by the browser.
            if (string.IsNullOrWhiteSpace(providerEmail) ||
                !string.Equals(
                    providerEmail,
                    model.Email,
                    StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "The submitted email does not match the Microsoft account.";

                return RedirectToAction(nameof(Login));
            }

            // Prevent automatic linking with an existing local account.
            var existingUser =
                await _userManager.FindByEmailAsync(providerEmail);

            if (existingUser != null)
            {
                TempData["ErrorMessage"] =
                    "An account with this email already exists. Please use your existing login.";

                return RedirectToAction(nameof(Login));
            }

            var user = new IdentityUser
            {
                UserName = providerEmail,
                Email = providerEmail,
                EmailConfirmed = false
            };

            var createResult = await _userManager.CreateAsync(user);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            // Link the Microsoft account to the new SportSphere user.
            var loginResult = await _userManager.AddLoginAsync(user, info);

            if (!loginResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in loginResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            // Every public Microsoft registration receives NormalUser.
            var roleResult = await _userManager.AddToRoleAsync(
                user, "NormalUser");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            await _signInManager.SignInAsync(user, isPersistent: false);

            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Dashboard");
        }


        // Get : Account/Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        //Post: Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "NormalUser");

                if (roleResult.Succeeded)
                {
                    TempData["SuccessMessage"] = "Registration successful .Please log in.";

                    return RedirectToAction("Login");
                }

                // Remove the account i the role assignment fail.
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);

                }
                return View(model);


            }
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);

        }

        //Get: Account/Login
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            return  View(new LoginViewModel
            {
                ReturnUrl =  returnUrl
            });
        }



        //POST: Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");

                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl);
                }
                return RedirectToAction("Index", "Dashboard");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Your Account is temporarily locked , Please try again later.");

            }

            else
            {
                ModelState.AddModelError(string.Empty, " Invalid email or password."); 

            }

            return View(model);

        }



        // GET: Account/SetPassword
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> SetPassword(
            string? userId,
            string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(token))
            {
                return BadRequest("Invalid invitation link.");
            }

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null || user.EmailConfirmed)
            {
                return BadRequest("This invitation is invalid or has already been used.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("MatchOfficial"))
            {
                return BadRequest("This invitation is not valid.");
            }

            var model = new SetPasswordViewModel
            {
                UserId = userId,
                Token = token
            };

            return View(model);
        }


        // POST: Account/SetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPassword(
            SetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.UserId);

            if (user == null || user.EmailConfirmed)
            {
                return BadRequest(
                    "This invitation is invalid or has already been used.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("MatchOfficial"))
            {
                return BadRequest("This invitation is not valid.");
            }

            // Confirm the email as part of the password update.
            user.EmailConfirmed = true;

            var result = await _userManager.ResetPasswordAsync(
                user,
                model.Token,
                model.Password);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Your MatchOfficial account is ready. Please log in.";

                return RedirectToAction(nameof(Login));
            }

            // ResetPasswordAsync did not successfully update the user.
            user.EmailConfirmed = false;

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }


        // POST: Account/Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

    }
}
