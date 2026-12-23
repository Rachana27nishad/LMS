using Microsoft.AspNetCore.Mvc;

namespace LMS.Controllers
{
    public class ProfileController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
