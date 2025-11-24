using Microsoft.AspNetCore.Mvc;
using MyPortafolio.Utilities.Services;

namespace MyPortafolio.Controllers
{
    // Controllers/AccountController.cs
    public class AccountController : Controller
    {
        private readonly SecureAuthService _authService;

        public AccountController(SecureAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            var user = _authService.Authenticate(username, password);

            if (user != null)
            {
                // Crear sesión
                HttpContext.Session.SetString("Username", user.Username);
                HttpContext.Session.SetString("Role", user.Role);

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Usuario o contraseña incorrectos";
            return View();
        }

        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
