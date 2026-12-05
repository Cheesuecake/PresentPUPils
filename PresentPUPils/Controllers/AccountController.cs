using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Find the user by email, then sign in with their actual username
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user, model.Password, isPersistent: false, lockoutOnFailure: false);

                if (result.Succeeded)
                    return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied() => Content("Access denied.");

        [HttpGet]
        public IActionResult Register() => View(new RegisterViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email?.Trim() ?? string.Empty;
            bool isPupWebmail = email.EndsWith("@pup.edu.ph", StringComparison.OrdinalIgnoreCase) || email.EndsWith("@iskolarngbayan.pup.edu.ph", StringComparison.OrdinalIgnoreCase);

            if (!isPupWebmail)
            {
                ModelState.AddModelError(nameof(model.Email), "Please use a PUP webmail address.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim(),
                Faculty = model.Faculty,
                Course = model.Course,
                Section = model.Section,
                YearLevel = model.YearLevel,
                IsAdmin = false
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            var allowedRoles = new[] { "Student", "Professor", "Secretary", "President" };
            var role = allowedRoles.Contains(model.Role) ? model.Role : "Student";
            if (await _roleManager.RoleExistsAsync(role))
                await _userManager.AddToRoleAsync(user, role);

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            return RedirectToAction(nameof(ConfirmWebmail), new { userId = user.Id, token });
        }

        [HttpGet]
        public IActionResult ConfirmWebmail(string userId, string token)
        {
            ViewBag.UserId = userId;
            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmWebmail(string userId, string token, string? codeInput)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                TempData["Username"] = $"{user.FirstName} {user.LastName}";
                return RedirectToAction(nameof(AccountCreated));
            }

            ModelState.AddModelError(string.Empty, "Could not confirm your webmail address.");
            ViewBag.UserId = userId;
            ViewBag.Token = token;
            return View();
        }

        [HttpGet]
        public IActionResult AccountCreated() => View();

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                // In production, email this reset link; for testing/flow you can pass token/email
                TempData["ResetEmail"] = user.Email;
                TempData["ResetToken"] = token;
            }
            return View("LinkRequested");
        }

        [HttpGet]
        public IActionResult ResetPassowrd(string? email = null, string? token = null)
        {
            ViewBag.Email = email ?? TempData["ResetEmail"];
            ViewBag.Token = token ?? TempData["ResetToken"];
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string email, string token, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError(string.Empty, "Passwords do not match.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
            if (result.Succeeded)
                return View("ResetPasswordSuccess");

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAccountInfo(string firstName, string lastName, string? faculty, string? section, int? yearLevel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            user.FirstName = firstName.Trim();
            user.LastName = lastName.Trim();
            user.Faculty = faculty;
            user.Section = section;
            user.YearLevel = yearLevel;

            await _userManager.UpdateAsync(user);
            return RedirectToAction(nameof(Settings));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(string password, bool confirmDelete)
        {
            if (!confirmDelete)
            {
                ModelState.AddModelError(string.Empty, "Please confirm account deletion.");
                return RedirectToAction(nameof(Settings));
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var passwordValid = await _userManager.CheckPasswordAsync(user, password);
            if (!passwordValid)
            {
                TempData["DeleteError"] = "Incorrect password.";
                return RedirectToAction(nameof(Settings));
            }

            await _signInManager.SignOutAsync();
            await _userManager.DeleteAsync(user);
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Settings()
        {
            var user = await _userManager.GetUserAsync(User);
            return View(user);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}