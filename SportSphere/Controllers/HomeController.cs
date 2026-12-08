using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportSphere.Models;
using System.Diagnostics;

namespace SportSphere.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [AllowAnonymous]
        public IActionResult StatusCode(int code)
        {
            if (code == 404)
            {
                Response.StatusCode = 404;
                return View("NotFound");
            }

            if (code == 403)
            {
                Response.StatusCode = 403;
                return View("~/Views/Account/AccessDenied.cshtml");
            }
            Response.StatusCode = code;

            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }


        //[HttpGet]
        //[Authorize(Roles = "Admin")]
        //public async Task<IActionResult> TestEmail(
        //    [FromServices] SportSphere.Services.IEmailSender emailSender)
        //{
        //    await emailSender.SendEmailAsync(
        //        "prameela.sigalapallivaluecreed@gmail.com",
        //        "SportSphere Email Test",
        //        "<h2>Congratulations!</h2>" +
        //        "<p>SportSphere email service is working successfully.</p>");

        //    return Content("Test email sent successfully.");
        //}

    }
}
