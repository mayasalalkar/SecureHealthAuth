using Microsoft.AspNetCore.Mvc;
using SecureHealthAuth.BusinessLogic.Services;
using SecureHealthAuth.Models.ViewModels;

namespace SecureHealthAuth.Controllers
{
    public class AdminController : Controller
    {
        private readonly AuthService _authService;
        private readonly IConfiguration _configuration;

        public AdminController(AuthService authService, IConfiguration configuration)
        {
            _authService = authService;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");
            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            return View();
        }

        [HttpGet]
        public IActionResult AddUser()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(AddUserViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var baseUrl = _configuration["AppSettings:BaseUrl"];
                await _authService.AddUserByAdminAsync(model, baseUrl);
                TempData["SuccessMessage"] = "User added successfully! Login link sent to their email.";
                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }
    }
}
