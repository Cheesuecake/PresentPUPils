
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using PresentPUPils.Models;
using System.IO;
using System.Linq;

namespace PresentPUPils.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailSender _emailSender;
        private readonly IWebHostEnvironment _environment;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IEmailSender emailSender,
            IWebHostEnvironment environment)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _emailSender = emailSender;
            _environment = environment;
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
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());

            if (user != null)
            {
                if (user.IsDeleted)
                {
                    ModelState.AddModelError(
                        "", "This account has been deactivated.");

                    return View(model);
                }

                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    isPersistent: false,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    if (await _userManager.IsInRoleAsync(user, "Professor") ||
                        await _userManager.IsInRoleAsync(user, "Secretary"))
                    {
                        return RedirectToAction("Index", "Professor");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        return RedirectToAction("Index", "Home");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Student"))
                    {
                        return RedirectToAction("Index", "Student");
                    }

                    await _signInManager.SignOutAsync();

                    ModelState.AddModelError(
                        "", "Your account does not have an assigned role.");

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
                ModelState.AddModelError("", "Please complete all required fields.");
                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match.");
                return View();
            }

            // EMAIL VALIDATION (PUP Webmail or Gmail)
            string email = webmail.Trim().ToLowerInvariant();

            var emailValidator =
                new System.ComponentModel.DataAnnotations.EmailAddressAttribute();

            bool isAllowedDomain =
                email.EndsWith("@iskolarngbayan.pup.edu.ph") ||
                email.EndsWith("@gmail.com");

            if (!emailValidator.IsValid(email) || !isAllowedDomain)
            {
                ModelState.AddModelError(
                    "", "Please use your PUP Webmail or a valid Gmail address.");

                return View();
            }

            // VALIDATE SELECTED ROLE
            string selectedRole = role.Trim().ToLower();

            if (selectedRole != "student" &&
                selectedRole != "professor" &&
                selectedRole != "secretary")
            {
                ModelState.AddModelError("", "Invalid account role.");
                return View();
            }

            // VALIDATE SELECTED PROGRAM
            string selectedProgram = program.Trim().ToLower();

            if (selectedProgram != "computer-science" &&
                selectedProgram != "information-technology")
            {
                ModelState.AddModelError("", "Invalid program selection.");
                return View();
            }

            // CHECK EXISTING EMAIL
            var existingUser = await _userManager.FindByEmailAsync(email);

            if (existingUser != null)
            {
                ModelState.AddModelError("", "This email is already registered.");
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
                MiddleName = middleName?.Trim() ?? string.Empty,
                Program = selectedProgram,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);

                return View();
            }

            if (!await _roleManager.RoleExistsAsync(roleName))
                await _roleManager.CreateAsync(new IdentityRole(roleName));

            var roleResult = await _userManager.AddToRoleAsync(user, roleName);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View();
            }

            var confirmationToken =
                await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var confirmLink = Url.Action(
                nameof(ConfirmWebmail),
                "Account",
                new { email = user.Email, token = confirmationToken },
                protocol: Request.Scheme);

            await _emailSender.SendEmailAsync(
                user.Email!,
                "Confirm Your PUP Webmail - Present PUPils",
                $"<p>Hello {user.FirstName},</p><p>Confirm your account here: <a href=\"{confirmLink}\">Verify Webmail</a></p>");

            TempData["SignupName"] = user.FirstName;
            TempData["SignupEmail"] = user.Email;
            TempData["ConfirmationToken"] = confirmationToken;

            return RedirectToAction(
                nameof(ConfirmWebmail),
                new { email = user.Email, token = confirmationToken });
        }

        // CONFIRM EMAIL PAGE
        [HttpGet]
        public IActionResult ConfirmWebmail()
        {
            ViewBag.Name = TempData["SignupName"] ?? "User";
            ViewBag.Email = TempData["SignupEmail"] as string;
            ViewBag.Token = TempData["ConfirmationToken"] as string;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmWebmail(string email, string token)
        {
            ViewBag.Email = email;
            ViewBag.Token = token;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError(
                    "", "Email and confirmation token are required.");

                return View();
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());

            if (user == null)
            {
                ModelState.AddModelError("", "Account not found.");
                return View();
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (result.Succeeded)
            {
                TempData["SignupEmail"] = user.Email;

                return RedirectToAction(
                    nameof(AccountCreated),
                    new { email = user.Email });
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View();
        }

        // FORGOT PASSWORD PAGE
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ViewBag.ShowSuccessModal = TempData["ShowSuccessModal"] != null;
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
                    "Email", "Please enter your email address.");

                return View();
            }

            email = email.Trim().ToLowerInvariant();

            var emailValidator =
                new System.ComponentModel.DataAnnotations.EmailAddressAttribute();

            if (!emailValidator.IsValid(email))
            {
                ModelState.AddModelError(
                    "Email", "Please enter a valid email address.");

                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user != null && !user.IsDeleted)
            {
                var token =
                    await _userManager.GeneratePasswordResetTokenAsync(user);

                var resetLink = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { email = user.Email, token },
                    protocol: Request.Scheme);

                await _emailSender.SendEmailAsync(
                    user.Email!,
                    "Reset Your Password - Present PUPils",
                    $"<p>Hello {user.FirstName},</p><p>Reset your password using this link: <a href=\"{resetLink}\">Reset Password</a></p>");
            }

            TempData["ShowSuccessModal"] = true;
            return RedirectToAction(nameof(ForgotPassword));
        }

        // RESET PASSWORD PAGE
        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email))
                email = TempData["SignupEmail"] as string;

            ViewBag.Email = email;
            ViewBag.Token = token;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string email,
            string token,
            string newPassword,
            string confirmPassword)
        {
            ViewBag.Email = email;
            ViewBag.Token = token;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError(
                    string.Empty, "Invalid password reset request.");

                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError(
                    string.Empty, "Passwords do not match.");

                return View();
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());

            if (user == null || user.IsDeleted)
                return RedirectToAction(nameof(Login));

            var result = await _userManager.ResetPasswordAsync(
                user, token, newPassword);

            if (result.Succeeded)
                return View("ResetPasswordSuccess");

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View();
        }

        // ACCOUNT CREATED SUCCESSFULLY PAGE
        [HttpGet]
        public async Task<IActionResult> AccountCreated(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                email = TempData["SignupEmail"] as string;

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

        // SETTINGS PAGE
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Settings()
        {
            var user = await _userManager.GetUserAsync(User);
            return View(user);
        }

        // EDIT ACCOUNT INFORMATION
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAccountInfo(
            string firstName,
            string lastName,
            string? faculty,
            string? section,
            int? yearLevel)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (!string.IsNullOrWhiteSpace(firstName))
                user.FirstName = firstName.Trim();

            if (!string.IsNullOrWhiteSpace(lastName))
                user.LastName = lastName.Trim();

            user.Faculty = faculty?.Trim();
            user.Section = section?.Trim();
            user.YearLevel = yearLevel;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Settings));
            }

            TempData["Success"] = "Account information updated.";
            return RedirectToAction(nameof(Settings));
        }


        // CHANGE PASSWORD
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "New passwords do not match.";
                return RedirectToAction("EditAccountInformation", "Student");
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var result = await _userManager.ChangePasswordAsync(
                user, currentPassword, newPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["PasswordSuccess"] = "Password changed successfully.";
            }
            else
            {
                TempData["PasswordError"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction("EditAccountInformation", "Student");
        }


        // CHANGE PROFILE PICTURE
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeProfilePicture(
            IFormFile? profilePicture)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (profilePicture == null || profilePicture.Length == 0)
            {
                TempData["ProfileError"] = "Please select an image file.";
                return RedirectToAction(nameof(Settings));
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            var extension =
                Path.GetExtension(profilePicture.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                TempData["ProfileError"] =
                    "Only JPG, PNG, or WEBP files are allowed.";

                return RedirectToAction(nameof(Settings));
            }

            var uploadDir = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "profiles");

            Directory.CreateDirectory(uploadDir);

            var fileName = $"{user.Id}_{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadDir, fileName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await profilePicture.CopyToAsync(stream);
            }

            user.ProfilePictureUrl = $"/uploads/profiles/{fileName}";

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["ProfileError"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Settings));
            }

            TempData["Success"] = "Profile picture updated.";
            return RedirectToAction(nameof(Settings));
        }

        // DELETE ACCOUNT - SOFT DELETE
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(
            string password,
            bool confirmDelete)
        {
            if (!confirmDelete)
            {
                TempData["DeleteError"] =
                    "Please confirm account deletion.";

                return RedirectToAction(nameof(Settings));
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(password) ||
                !await _userManager.CheckPasswordAsync(user, password))
            {
                TempData["DeleteError"] = "Incorrect password.";
                return RedirectToAction(nameof(Settings));
            }

            // Deactivate account; preserve attendance and enrollment records.
            user.IsDeleted = true;
            user.ProfilePictureUrl = null;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["DeleteError"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Settings));
            }

            await _signInManager.SignOutAsync();

            TempData["DeleteSuccess"] =
                "Your account has been deactivated successfully.";

            return RedirectToAction("Index", "Home");
        }
    }
}
