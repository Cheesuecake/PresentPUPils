using Microsoft.AspNetCore.Mvc;

namespace PresentPUPils.Controllers
{
    public class StudentController : Controller
    {
        public IActionResult StudentPage()
        {
            return View();
        }

        public IActionResult AccountSettings()
        {
            return View();
        }
    }
}
