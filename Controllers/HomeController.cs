using Microsoft.AspNetCore.Mvc;

namespace MyPortafolio.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction("FileIndex", "File"); // ← Que FileController maneje la data
        }
    }
}
