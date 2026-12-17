using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly EmailSender _emailSender;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            EmailSender emailSender,
            IWebHostEnvironment environment,
            ILogger<AccountController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _emailSender = emailSender;
            _environment = environment;
            _logger = logger;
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

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user != null)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    isPersistent: false,
                    lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    if (await _userManager.IsInRoleAsync(user, "Professor"))
                    {
                        return RedirectToAction("Index", "Professor");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Student") ||
                        await _userManager.IsInRoleAsync(user, "Secretary"))
                    {
                        return RedirectToAction("Index", "Student");
                    }

                    if (await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        return RedirectToAction("Index", "Home");
                    }

                    await _signInManager.SignOutAsync();
                    ModelState.AddModelError("", "Your account does not have an assigned role.");
                    return View(model);
                }
            }

            ModelState.AddModelError("", "Invalid email or password, or your email has not been confirmed. If needed, request a new confirmation link.");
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
                    "",
                    "Please use your PUP Webmail or a valid Gmail address."
                );
                return View();
            }

            // VALIDATE SELECTED ROLE
            string selectedRole = role.Trim().ToLower();
            if (selectedRole != "student" &&
                selectedRole != "professor")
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

            // Send verification through email only. Never expose the token in
            // the signup redirect or TempData.
            bool sent = await TrySendIdentityEmailAsync(user, confirmation: true);

            TempData["SignupName"] = user.FirstName;
            TempData["SignupEmail"] = user.Email;
            if (!sent)
            {
                TempData["ConfirmationNotice"] =
                    "Your account was created, but we could not send the confirmation email. Please request another link.";
            }

            return RedirectToAction(nameof(ConfirmWebmail));
        }

        // CONFIRM EMAIL PAGE
        // The initial signup redirect has no token. The emailed link supplies it.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ConfirmWebmail(string? email, string? token)
        {
            ViewBag.Name = TempData["SignupName"] as string ?? "User";
            ViewBag.Email = email ?? (TempData["SignupEmail"] as string);
            ViewBag.Token = token;
            ViewBag.ConfirmationNotice = TempData["ConfirmationNotice"] as string;
            ViewBag.ResendNotice = TempData["ResendNotice"] as string;

            return View();
        }

        // Explicit ActionName keeps the same route while avoiding a duplicate
        // C# method signature for the GET and POST actions.
        [HttpPost]
        [ActionName(nameof(ConfirmWebmail))]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ConfirmWebmailPost(string? email, string? token)
        {
            ViewBag.Name = "User";
            ViewBag.Email = email;
            ViewBag.Token = token;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "This confirmation link is incomplete. Request a new link.");
                return View(nameof(ConfirmWebmail));
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user == null)
            {
                ModelState.AddModelError("", "This confirmation link is invalid or expired. Request a new link.");
                return View(nameof(ConfirmWebmail));
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                TempData["ConfirmedSignupName"] = user.FirstName ?? "User";
                return RedirectToAction(nameof(AccountCreated));
            }

            ModelState.AddModelError("", "This confirmation link is invalid or expired. Request a new link.");
            return View(nameof(ConfirmWebmail));
        }

        // RESEND EMAIL CONFIRMATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ResendConfirmation(string? email)
        {
            if (!string.IsNullOrWhiteSpace(email) &&
                new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email.Trim()))
            {
                var user = await _userManager.FindByEmailAsync(email.Trim());
                if (user != null && !await _userManager.IsEmailConfirmedAsync(user))
                {
                    await TrySendIdentityEmailAsync(user, confirmation: true);
                }
            }

            // Use the same reply for existing, unknown and already confirmed
            // accounts to avoid revealing which email addresses are registered.
            TempData["ResendNotice"] =
                "If this address belongs to an unconfirmed account, a confirmation link will be sent when email service is available. Check your inbox or spam.";
            return RedirectToAction(nameof(ConfirmWebmail));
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
        public async Task<IActionResult> ForgotPassword(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("Email", "Please enter your email address.");
                return View();
            }

            email = email.Trim().ToLowerInvariant();

            var emailValidator = new System.ComponentModel.DataAnnotations.EmailAddressAttribute();
            if (!emailValidator.IsValid(email))
            {
                ModelState.AddModelError("Email", "Please enter a valid email address.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user != null && await _userManager.IsEmailConfirmedAsync(user))
            {
                await TrySendIdentityEmailAsync(user, confirmation: false);
            }

            // Always return the same message, including for an unknown email.
            TempData["ShowSuccessModal"] = true;
            return RedirectToAction(nameof(ForgotPassword));
        }

        // RESET PASSWORD PAGE
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ResetPassword(string? email, string? token)
        {
            ViewBag.Email = email;
            ViewBag.Token = token;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "Open the password reset link from your email, or request a new one.");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ResetPassword(
            string? email, string? token, string? newPassword, string? confirmPassword)
        {
            ViewBag.Email = email;
            ViewBag.Token = token;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                ModelState.AddModelError("", "Invalid password reset request. Please request a new link.");
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Enter and confirm your new password. Both passwords must match.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user == null || !await _userManager.IsEmailConfirmedAsync(user))
            {
                ModelState.AddModelError("", "This password reset link is invalid or expired. Request a new link.");
                return View();
            }

            var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
            if (result.Succeeded)
            {
                TempData["PasswordResetSucceeded"] = "true";
                return RedirectToAction(nameof(ResetPasswordSuccess));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View();
        }

        // RESET PASSWORD SUCCESS: reachable after a successful database update.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ResetPasswordSuccess()
        {
            if (TempData["PasswordResetSucceeded"] as string != "true")
                return RedirectToAction(nameof(Login));

            return View();
        }

        // ACCOUNT CREATED SUCCESSFULLY PAGE
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult AccountCreated()
        {
            var name = TempData["ConfirmedSignupName"] as string;
            if (name == null)
                return RedirectToAction(nameof(Login));

            ViewBag.Name = string.IsNullOrWhiteSpace(name) ? "User" : name;
            return View();
        }

        // Shared Identity email handling. Tokens are generated by Identity and
        // sent only through email; never log or display the token on signup.
        private async Task<bool> TrySendIdentityEmailAsync(ApplicationUser user, bool confirmation)
        {
            try
            {
                var token = confirmation
                    ? await _userManager.GenerateEmailConfirmationTokenAsync(user)
                    : await _userManager.GeneratePasswordResetTokenAsync(user);

                var action = confirmation ? nameof(ConfirmWebmail) : nameof(ResetPassword);
                var link = Url.Action(action, "Account",
                    new { email = user.Email, token }, protocol: Request.Scheme);

                if (string.IsNullOrWhiteSpace(link) || string.IsNullOrWhiteSpace(user.Email))
                    throw new InvalidOperationException("Unable to create an identity email link.");

                var safeName = HtmlEncoder.Default.Encode(user.FirstName ?? "User");
                var safeLink = HtmlEncoder.Default.Encode(link);
                var subject = confirmation
                    ? "Confirm Your Email - Present PUPils"
                    : "Reset Your Password - Present PUPils";
                var callToAction = confirmation ? "Confirm email address" : "Reset password";

                await _emailSender.SendRequiredEmailAsync(
                    user.Email, subject,
                    $"<p>Hello {safeName},</p><p><a href=\"{safeLink}\">{callToAction}</a></p><p>If you did not request this, you can ignore this email.</p>");

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(
                    "Identity email could not be sent. Error type: {ErrorType}",
                    ex.GetType().Name);

                return false;
            }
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
        public async Task<IActionResult> EditAccountInfo(string firstName, string lastName, string? faculty, string? section, int? yearLevel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!string.IsNullOrWhiteSpace(firstName))
                user.FirstName = firstName.Trim();
            if (!string.IsNullOrWhiteSpace(lastName))
                user.LastName = lastName.Trim();

            user.Faculty = faculty?.Trim();
            user.Section = section?.Trim();
            user.YearLevel = yearLevel;

            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Account information updated.";
            return RedirectToAction(nameof(Settings));
        }

        // CHANGE PASSWORD
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "New passwords do not match.";
                return RedirectToAction(nameof(Settings));
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                TempData["Success"] = "Password changed successfully.";
            }
            else
            {
                TempData["PasswordError"] = string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Settings));
        }

        // CHANGE PROFILE PICTURE
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeProfilePicture(IFormFile? profilePicture)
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
            var extension = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                TempData["ProfileError"] = "Only JPG, PNG, or WEBP files are allowed.";
                return RedirectToAction(nameof(Settings));
            }

            var uploadDir = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(uploadDir);

            var fileName = $"{user.Id}_{Guid.NewGuid()}{extension}";
            var fullPath = Path.Combine(uploadDir, fileName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await profilePicture.CopyToAsync(stream);
            }

            user.ProfilePictureUrl = $"/uploads/profiles/{fileName}";
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Profile picture updated.";
            return RedirectToAction(nameof(Settings));
        }

        // DELETE ACCOUNT
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(
            string password,
            bool confirmDelete)
        {
            if (!confirmDelete)
            {
                TempData["DeleteError"] = "Please confirm account deletion.";
                return RedirectToAction(nameof(Settings));
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (!await _userManager.CheckPasswordAsync(user, password))
            {
                TempData["DeleteError"] = "Incorrect password.";
                return RedirectToAction(nameof(Settings));
            }

            await _signInManager.SignOutAsync();
            await _userManager.DeleteAsync(user);

            return RedirectToAction("Index", "Home");
        }
    }
}
