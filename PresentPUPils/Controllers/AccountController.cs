
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // LOGIN PAGE
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // LOGIN PROCESS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user != null)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    isPersistent: false,
                    lockoutOnFailure: false
                );

                if (result.Succeeded)
                {
                    if (await _userManager.IsInRoleAsync(user, "Professor"))
                    {
                        return RedirectToAction("Index", "Professor");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Student"))
                    {
                        // Temporary destination until Student Dashboard is created.
                        return RedirectToAction("Index", "Home");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        return RedirectToAction("Index", "Home");
                    }

                    await _signInManager.SignOutAsync();

                    ModelState.AddModelError(
                        "",
                        "Your account does not have an assigned role."
                    );

                    return View(model);
                }
            }

            ModelState.AddModelError("", "Invalid email or password.");

            return View(model);
        }

        // SIGNUP PAGE
        [HttpGet]
        public IActionResult Signup()
        {
            return View();
        }

        // CREATE ACCOUNT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Signup(
            string firstName,
            string lastName,
            string? middleName,
            string webmail,
            string password,
            string confirmPassword,
            string role,
            string program)
        {
            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(webmail) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(role) ||
                string.IsNullOrWhiteSpace(program))
            {
                ModelState.AddModelError(
                    "",
                    "Please complete all required fields."
                );

                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match.");
                return View();
            }

            string email = webmail.Trim().ToLower();

            if (!email.EndsWith("@iskolarngbayan.pup.edu.ph"))
            {
                ModelState.AddModelError(
                    "",
                    "Please use your PUP Webmail."
                );

                return View();
            }

            // Validate selected role
            string selectedRole = role.Trim().ToLower();

            if (selectedRole != "student" &&
                selectedRole != "professor")
            {
                ModelState.AddModelError("", "Invalid account role.");
                return View();
            }

            // Validate selected program
            string selectedProgram = program.Trim().ToLower();

            if (selectedProgram != "computer-science" &&
                selectedProgram != "information-technology")
            {
                ModelState.AddModelError("", "Invalid program selection.");
                return View();
            }

            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "",
                    "This email is already registered."
                );

                return View();
            }

            string roleName = selectedRole == "professor"
                ? "Professor"
                : "Student";

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                MiddleName = middleName?.Trim() ?? "",
                Program = selectedProgram,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user,
                    roleName
                );

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError("", error.Description);
                    }

                    return View();
                }

                TempData["SignupName"] = user.FirstName;
                TempData["SignupEmail"] = user.Email;

                return RedirectToAction(nameof(ConfirmWebmail));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View();
        }

        // CONFIRM WEBMAIL PAGE
        [HttpGet]
        public IActionResult ConfirmWebmail()
        {
            ViewBag.Name = TempData["SignupName"] ?? "User";

            return View();
        }

        // FORGOT PASSWORD PAGE
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ViewBag.ShowSuccessModal =
                TempData["ShowSuccessModal"] != null;

            return View();
        }

        // FORGOT PASSWORD REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(
                    "Email",
                    "Please enter your PUP Webmail."
                );

                return View();
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());

            if (user != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                var resetLink = Url.Action(
                    "ResetPassword",
                    "Account",
                    new
                    {
                        email = user.Email,
                        token = token
                    },
                    protocol: Request.Scheme
                );

                // TODO: Connect email service later.
            }

            TempData["ShowSuccessModal"] = true;

            return RedirectToAction(nameof(ForgotPassword));
        }

        // RESET PASSWORD PAGE
        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                email = TempData["SignupEmail"] as string;
            }

            ViewBag.Email = email;
            ViewBag.Token = token;

            return View();
        }

        // ACCOUNT CREATED SUCCESSFULLY PAGE
        [HttpGet]
        public async Task<IActionResult> AccountCreated(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                email = TempData["SignupEmail"] as string;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Name = "User";
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());

            ViewBag.Name = user?.FirstName ?? "User";

            return View();
        }

        // LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login");
        }

        // ACCESS DENIED
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return Content("Access denied.");
        }
    }
}
