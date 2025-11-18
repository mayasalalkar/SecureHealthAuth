using Microsoft.AspNetCore.Mvc;
using SecureHealthAuth.BusinessLogic.Services;
using SecureHealthAuth.Models.ViewModels;

namespace SecureHealthAuth.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _authService;
        private readonly EmailService _emailService;

        public AccountController(AuthService authService, EmailService emailService)
        {
            _authService = authService;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult AdminRegister()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AdminRegister(AdminRegistrationViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var user = await _authService.RegisterAdminAsync(model);
                var otpCode = await _authService.GenerateOtpAsync(user.UserId);
                await _emailService.SendOtpEmailAsync(user.Email, user.Name, otpCode);

                TempData["SuccessMessage"] = "Registration successful! OTP has been sent to your email.";
                return RedirectToAction("VerifyOtp", new { userId = user.UserId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult VerifyOtp(int userId)
        {
            var model = new VerifyOtpViewModel { UserId = userId };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var isValid = await _authService.ValidateOtpAsync(model.UserId, model.OtpCode);
            if (!isValid)
            {
                ModelState.AddModelError("", "Invalid or expired OTP");
                return View(model);
            }

            return RedirectToAction("SetPassword", new { userId = model.UserId });
        }

        [HttpGet]
        public IActionResult SetPassword(int userId)
        {
            var model = new SetPasswordViewModel { UserId = userId };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SetPassword(SetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.SetPasswordAsync(model.UserId, model.Password);
            if (!result)
            {
                ModelState.AddModelError("", "Failed to set password");
                return View(model);
            }

            TempData["SuccessMessage"] = "Password set successfully! Please login.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult SetPasswordFromLink(string token)
        {
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login");

            var user = _authService.GetUserByTokenAsync(token).Result;
            if (user == null)
            {
                TempData["ErrorMessage"] = "Invalid or expired link";
                return RedirectToAction("Login");
            }

            ViewBag.Token = token;
            return View("SetPasswordFromLink", new SetPasswordFromLinkViewModel { Token = token });
        }

        [HttpPost]
        public async Task<IActionResult> SetPasswordFromLink(SetPasswordFromLinkViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _authService.GetUserByTokenAsync(model.Token);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Invalid or expired link";
                return RedirectToAction("Login");
            }

            var otpCode = await _authService.GenerateOtpAsync(user.UserId);
            await _emailService.SendOtpEmailAsync(user.Email, user.Name, otpCode);

            TempData["PasswordToSet"] = model.Password;
            TempData["SuccessMessage"] = "OTP has been sent to your email for verification.";
            return RedirectToAction("VerifyOtpForNewUser", new { userId = user.UserId });
        }

        [HttpGet]
        public IActionResult VerifyOtpForNewUser(int userId)
        {
            var model = new VerifyOtpViewModel { UserId = userId };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> VerifyOtpForNewUser(VerifyOtpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var isValid = await _authService.ValidateOtpAsync(model.UserId, model.OtpCode);
            if (!isValid)
            {
                ModelState.AddModelError("", "Invalid or expired OTP");
                return View(model);
            }

            var password = TempData["PasswordToSet"]?.ToString();
            if (string.IsNullOrEmpty(password))
            {
                TempData["ErrorMessage"] = "Session expired. Please try again.";
                return RedirectToAction("Login");
            }

            await _authService.SetPasswordAsync(model.UserId, password);

            TempData["SuccessMessage"] = "Account verified successfully! Please login.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _authService.AuthenticateAsync(model.EmailOrMobile, model.Password);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid credentials or unverified account");
                return View(model);
            }

            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("UserName", user.Name);
            HttpContext.Session.SetString("UserRole", user.Role.ToString());

            return user.Role switch
            {
                Models.Entities.UserRole.Admin => RedirectToAction("Dashboard", "Admin"),
                Models.Entities.UserRole.Doctor => RedirectToAction("Dashboard", "Doctor"),
                Models.Entities.UserRole.Receptionist => RedirectToAction("Dashboard", "Receptionist"),
                Models.Entities.UserRole.Orthopedics => RedirectToAction("Dashboard", "Orthopedics"),
                _ => RedirectToAction("Login")
            };
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
