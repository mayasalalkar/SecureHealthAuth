using Microsoft.AspNetCore.Mvc;

namespace SecureHealthAuth.Controllers
{
    public class ReceptionistController : Controller
    {
        [HttpGet]
        public IActionResult Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("Login", "Account");

            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            return View();
        }
    }
}
