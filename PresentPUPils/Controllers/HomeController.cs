using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    public class HomeController : Controller
    {
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;

        public HomeController(IEmailSender emailSender, IConfiguration configuration)
        {
            _emailSender = emailSender;
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(string name, string email, string? subject, string message)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(message))
            {
                TempData["ContactError"] = "Please fill in your name, email, and message.";
                return RedirectToAction(nameof(Index));
            }

            var recipient = _configuration["EmailSettings:SenderEmail"] ?? email.Trim();
            var mailSubject = string.IsNullOrWhiteSpace(subject)
                ? $"[Present PUPils] Contact message from {name.Trim()}"
                : $"[Present PUPils] {subject.Trim()}";

            var safeMessage = WebUtility.HtmlEncode(message.Trim()).Replace("\n", "<br />");
            var body = $@"
                <p><strong>Name:</strong> {WebUtility.HtmlEncode(name.Trim())}</p>
                <p><strong>Email:</strong> {WebUtility.HtmlEncode(email.Trim())}</p>
                <p><strong>Message:</strong><br />{safeMessage}</p>";

            await _emailSender.SendEmailAsync(recipient, mailSubject, body);

            TempData["ContactSuccess"] = "Your message has been sent.";
            return RedirectToAction(nameof(Index));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}