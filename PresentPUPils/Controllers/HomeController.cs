using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Mvc;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    public class HomeController : Controller
    {
        private readonly EmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ILogger<HomeController> _logger;

        // Defaults match the four developers already listed on the Contact page.
        // Deployment can override them with EmailSettings:ContactRecipients.
        private static readonly string[] DefaultContactRecipients =
        {
            "abbygailbancod08@gmail.com",
            "cosinodylanaxle@gmail.com",
            "angelinefacal00@gmail.com",
            "kaishainocencio@gmail.com"
        };

        public HomeController(EmailSender emailSender, IConfiguration configuration, ILogger<HomeController> logger)
        {
            _emailSender = emailSender;
            _configuration = configuration;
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(string? name, string? email, string? subject, string? message)
        {
            name = name?.Trim() ?? string.Empty;
            email = email?.Trim() ?? string.Empty;
            message = message?.Trim() ?? string.Empty;

            if (name.Length == 0 || name.Length > 100 ||
                email.Length == 0 || email.Length > 254 ||
                message.Length == 0 || message.Length > 4000)
            {
                return ContactFailure("Please enter your name, email and a message of up to 4,000 characters.",
                    name, email, message);
            }

            if (!MailAddress.TryCreate(email, out var replyAddress) ||
                !string.Equals(replyAddress.Address, email, StringComparison.OrdinalIgnoreCase))
            {
                return ContactFailure("Please enter a valid email address.", name, email, message);
            }

            const string mailSubject = "[Present PUPils] New contact message";
            var safeMessage = WebUtility.HtmlEncode(message).Replace("\n", "<br />");
            var body = $@"
                <p><strong>Name:</strong> {WebUtility.HtmlEncode(name)}</p>
                <p><strong>Email:</strong> {WebUtility.HtmlEncode(email)}</p>
                <p><strong>Message:</strong><br />{safeMessage}</p>";

            var configuredRecipients = _configuration.GetSection("EmailSettings:ContactRecipients")
                .GetChildren()
                .Select(entry => entry.Value?.Trim())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!)
                .ToArray();

            var recipients = configuredRecipients.Length > 0 ? configuredRecipients : DefaultContactRecipients;

            try
            {
                await _emailSender.SendContactEmailAsync(recipients, replyAddress.Address, mailSubject, body);
            }
            catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException or ArgumentException)
            {
                // Do not log the visitor's message, the sender's password, or SMTP credentials.
                _logger.LogWarning("Contact SMTP send could not be confirmed. Error type: {ErrorType}", ex.GetType().Name);
                return ContactFailure("We could not confirm sending your message to the developers. Please try again later.",
                    name, email, message);
            }

            TempData["ContactSuccess"] = "Your message has been sent to the developers.";
            return RedirectToAction(nameof(Index), "Home", routeValues: null, fragment: "contact");
        }

        private IActionResult ContactFailure(string error, string name, string email, string message)
        {
            ViewData["ContactError"] = error;
            // Keep the submitted text visible so the visitor can correct or retry it.
            ViewData["ContactName"] = name;
            ViewData["ContactEmail"] = email;
            ViewData["ContactMessage"] = message;
            return View(nameof(Index));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}