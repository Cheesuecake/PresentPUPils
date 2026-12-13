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
        private readonly RoleManager<IdentityRole> _roleManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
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

                    if (await _userManager.IsInRoleAsync(user, "Secretary"))
                    {
                        // Temporary destination until Secretary Dashboard is created.
                        // Change this to the Secretary's page/controller when it exists.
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
                selectedRole != "professor" &&
                selectedRole != "secretary")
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

            string roleName = selectedRole switch
            {
                "professor" => "Professor",
                "secretary" => "Secretary",
                _ => "Student"
            };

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
        [Authorize]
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
    }
}
