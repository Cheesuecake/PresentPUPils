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

        public IActionResult StudentClasses()
        {
            return View();
        }

        public IActionResult StudentClassList()
        {
            return View();
        }

        public IActionResult SecretaryClasses()
        {
            return View();
        }

        public IActionResult SecretaryAttendance()
        {
            return View();
        }
    }
}
