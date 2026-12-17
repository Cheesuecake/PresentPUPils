using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    public partial class AccountController
    {
        private const string AccountRoles = "Professor,Student,Secretary";
        private const string SettingsView = "~/Views/Student/AccountSettings.cshtml";
        private const string EditView = "~/Views/Student/EditAccountInformation.cshtml";
        private const string PictureView = "~/Views/Student/ChangeProfilePicture.cshtml";
        private const string DeleteView = "~/Views/Student/DeleteAccount.cshtml";

        private async Task<ApplicationUser?> GetActiveAccountUserAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null && user.IsDeleted)
            {
                await _signInManager.SignOutAsync();
                return null;
            }
            return user;
        }

        private async Task PopulateAccountViewAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            ViewBag.FullName = user.FullName;
            ViewBag.Role = roles.Contains("Professor") ? "Professor"
                         : roles.Contains("Secretary") ? "Secretary" : "Student";
            ViewBag.Program = user.Program switch
            {
                "computer-science" => "Computer Science",
                "information-technology" => "Information Technology",
                null or "" => "Not specified",
                _ => user.Program
            };
            ViewBag.ProfilePictureUrl = user.ProfilePictureUrl;
            ViewBag.AccountController = "Account";
            ViewBag.HomeController = roles.Contains("Professor") ? "Professor" : "Student";
        }

        // Retain the original /Account/Settings route as a navigation alias.
        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        public IActionResult Settings() => RedirectToAction(nameof(AccountSettings));

        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> AccountSettings()
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            await PopulateAccountViewAsync(user);
            return View(SettingsView);
        }

        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> EditAccountInformation()
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            await PopulateAccountViewAsync(user);
            return View(EditView, new EditAccountInformationViewModel
            {
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                LastName = user.LastName,
                Email = user.Email ?? "",
                Program = user.Program,
                YearLevel = user.YearLevel,
                Section = user.Section
            });
        }

        [Authorize(Roles = AccountRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> EditAccountInfo(
            EditAccountInformationViewModel model,
            [FromServices] ApplicationDbContext context)
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            await PopulateAccountViewAsync(user);

            var proposedEmail = (model.Email ?? "").Trim().ToLowerInvariant();
            var emailChanged = !string.Equals(user.Email, proposedEmail, StringComparison.OrdinalIgnoreCase);
            var passwordChanged = !string.IsNullOrEmpty(model.NewPassword) ||
                                  !string.IsNullOrEmpty(model.ConfirmPassword);

            if (emailChanged && !(proposedEmail.EndsWith("@iskolarngbayan.pup.edu.ph", StringComparison.Ordinal) ||
                                  proposedEmail.EndsWith("@gmail.com", StringComparison.Ordinal)))
                ModelState.AddModelError(nameof(model.Email), "Please use your PUP Webmail or a valid Gmail address.");

            if (emailChanged && ModelState.IsValid)
            {
                var existing = await _userManager.FindByEmailAsync(proposedEmail);
                if (existing != null && existing.Id != user.Id)
                    ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
            }

            if (passwordChanged && (string.IsNullOrEmpty(model.NewPassword) ||
                                    model.NewPassword != model.ConfirmPassword))
                ModelState.AddModelError("", "Enter matching new passwords.");

            if ((emailChanged || passwordChanged) && ModelState.IsValid &&
                (string.IsNullOrEmpty(model.CurrentPassword) ||
                 !await _userManager.CheckPasswordAsync(user, model.CurrentPassword)))
                ModelState.AddModelError("", "Enter your correct current password to change your email or password.");

            if (!ModelState.IsValid)
                return View(EditView, model);

            // Identity and the profile use the same scoped DbContext. Roll back
            // the whole save if the password or profile update fails.
            try
            {
                await using (var transaction = await context.Database.BeginTransactionAsync())
                {
                    user.FirstName = model.FirstName.Trim();
                    user.MiddleName = model.MiddleName?.Trim() ?? "";
                    user.LastName = model.LastName.Trim();
                    user.Program = string.IsNullOrWhiteSpace(model.Program) ? null : model.Program.Trim();
                    user.YearLevel = model.YearLevel;
                    user.Section = string.IsNullOrWhiteSpace(model.Section) ? null : model.Section.Trim();

                    var result = await _userManager.UpdateAsync(user);
                    if (result.Succeeded && passwordChanged)
                        result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword!, model.NewPassword!);

                    if (!result.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        foreach (var error in result.Errors)
                            ModelState.AddModelError("", error.Description);
                        return View(EditView, model);
                    }

                    await transaction.CommitAsync();
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning("Account update failed. Error type: {ErrorType}", ex.GetType().Name);
                ModelState.AddModelError("", "Unable to save your account information. Please try again.");
                return View(EditView, model);
            }

            await _signInManager.RefreshSignInAsync(user);
            string message = passwordChanged
                ? "Account information and password updated."
                : "Account information updated.";

            if (emailChanged)
            {
                // Leave the old, confirmed login address unchanged until the
                // user presents a token delivered to the new email address.
                try
                {
                    var token = await _userManager.GenerateChangeEmailTokenAsync(user, proposedEmail);
                    var link = Url.Action(nameof(ConfirmEmailChange), "Account",
                        new { email = proposedEmail, token }, protocol: Request.Scheme);
                    if (string.IsNullOrWhiteSpace(link))
                        throw new InvalidOperationException("Unable to create email change link.");

                    await _emailSender.SendRequiredEmailAsync(proposedEmail,
                        "Confirm Your New Email - Present PUPils",
                        $"<p>Confirm your new email address:</p><p><a href=\"{HtmlEncoder.Default.Encode(link)}\">Confirm new email</a></p><p>If you did not request this, ignore this email.</p>");
                    message += " Check your new email for a confirmation link. Your current login email remains unchanged until confirmed.";
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning("Email change link could not be sent. Error type: {ErrorType}", ex.GetType().Name);
                    message += " Your email was not changed because the confirmation link could not be sent. Try again.";
                }
            }

            TempData["SettingsMessage"] = message;
            return RedirectToAction(nameof(AccountSettings));
        }

        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ConfirmEmailChange(string? email, string? token)
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
                return BadRequest("The confirmation link is incomplete.");
            ViewBag.Email = email;
            ViewBag.Token = token;
            return View();
        }

        [Authorize(Roles = AccountRoles)]
        [HttpPost]
        [ActionName(nameof(ConfirmEmailChange))]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ConfirmEmailChangePost(
            string? email, string? token, [FromServices] ApplicationDbContext context)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
                return BadRequest("The confirmation link is incomplete.");

            var normalized = email.Trim().ToLowerInvariant();
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(normalized) ||
                !(normalized.EndsWith("@iskolarngbayan.pup.edu.ph", StringComparison.Ordinal) ||
                  normalized.EndsWith("@gmail.com", StringComparison.Ordinal)))
                return BadRequest("Invalid email address.");

            try
            {
                await using (var transaction = await context.Database.BeginTransactionAsync())
                {
                    var duplicate = await _userManager.FindByEmailAsync(normalized);
                    if (duplicate != null && duplicate.Id != user.Id)
                    {
                        TempData["SettingsMessage"] = "This email address is no longer available.";
                        return RedirectToAction(nameof(AccountSettings));
                    }

                    var result = await _userManager.ChangeEmailAsync(user, normalized, token);
                    if (result.Succeeded)
                        result = await _userManager.SetUserNameAsync(user, normalized);

                    if (!result.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        TempData["SettingsMessage"] = "Could not confirm the new email. The link may be invalid or expired. Request a new link.";
                        return RedirectToAction(nameof(AccountSettings));
                    }

                    await transaction.CommitAsync();
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning("Email change failed. Error type: {ErrorType}", ex.GetType().Name);
                TempData["SettingsMessage"] = "Could not confirm the new email. It may no longer be available.";
                return RedirectToAction(nameof(AccountSettings));
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["SettingsMessage"] = "Your new email address is confirmed. Use it the next time you log in.";
            return RedirectToAction(nameof(AccountSettings));
        }

        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ChangeProfilePicture()
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            await PopulateAccountViewAsync(user);
            return View(PictureView);
        }

        [Authorize(Roles = AccountRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> ChangeProfilePicture(IFormFile? profilePicture)
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();

            if (profilePicture == null || profilePicture.Length < 8 ||
                profilePicture.Length > 5 * 1024 * 1024)
            {
                TempData["ProfileError"] = "Choose a JPG or PNG image no larger than 5 MB.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            var extension = Path.GetExtension(profilePicture.FileName).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png"))
            {
                TempData["ProfileError"] = "Only JPG and PNG images are allowed.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            var previousUrl = user.ProfilePictureUrl;
            string? filePath = null;
            try
            {
                await using var input = profilePicture.OpenReadStream();
                var header = new byte[8];
                await input.ReadExactlyAsync(header, HttpContext.RequestAborted);
                bool matches = extension == ".png"
                    ? header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                    : header[0] == 255 && header[1] == 216 && header[2] == 255;

                if (!matches)
                {
                    TempData["ProfileError"] = "The file contents do not match the selected image type.";
                    return RedirectToAction(nameof(ChangeProfilePicture));
                }

                var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
                var uploadDir = Path.Combine(webRoot, "uploads", "profile-pictures");
                Directory.CreateDirectory(uploadDir);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                filePath = Path.Combine(uploadDir, fileName);
                await using (var output = new FileStream(filePath, FileMode.CreateNew))
                {
                    await output.WriteAsync(header, HttpContext.RequestAborted);
                    await input.CopyToAsync(output, HttpContext.RequestAborted);
                }

                user.ProfilePictureUrl = $"/uploads/profile-pictures/{fileName}";
                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    TryDeleteFile(filePath);
                    TempData["ProfileError"] = "Unable to save your profile picture. Please try again.";
                    return RedirectToAction(nameof(ChangeProfilePicture));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                TryDeleteFile(filePath);
                _logger.LogWarning("Profile picture upload failed. Error type: {ErrorType}", ex.GetType().Name);
                TempData["ProfileError"] = "Unable to upload the picture. Please try again.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            TryDeleteStoredPicture(previousUrl);
            TempData["SettingsMessage"] = "Profile picture updated successfully.";
            return RedirectToAction(nameof(AccountSettings));
        }

        [Authorize(Roles = AccountRoles)]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> DeleteAccount()
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();
            await PopulateAccountViewAsync(user);
            return View(DeleteView);
        }

        [Authorize(Roles = AccountRoles)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(
            string? password, bool confirmDelete, [FromServices] ApplicationDbContext context)
        {
            var user = await GetActiveAccountUserAsync();
            if (user == null) return Challenge();

            if (!confirmDelete || string.IsNullOrEmpty(password))
            {
                TempData["DeleteError"] = "Select Yes and enter your password to confirm account deletion.";
                return RedirectToAction(nameof(DeleteAccount));
            }

            if (!await _userManager.CheckPasswordAsync(user, password))
            {
                TempData["DeleteError"] = "Incorrect password.";
                return RedirectToAction(nameof(DeleteAccount));
            }

            // Soft deletion: retain the Identity user row and ALL attendance,
            // enrollment and professor-owned class records.
            var previousPicture = user.ProfilePictureUrl;
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync();
                user.IsDeleted = true;
                user.ProfilePictureUrl = null;

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                    result = await _userManager.UpdateSecurityStampAsync(user);

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["DeleteError"] = "The account could not be deactivated. Please try again.";
                    return RedirectToAction(nameof(DeleteAccount));
                }

                await transaction.CommitAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning("Account deactivation failed. Error type: {ErrorType}", ex.GetType().Name);
                TempData["DeleteError"] = "The account could not be deactivated. Please contact your administrator if the problem persists.";
                return RedirectToAction(nameof(DeleteAccount));
            }

            TryDeleteStoredPicture(previousPicture);
            await _signInManager.SignOutAsync();
            TempData["AccountDeactivated"] = "Your account has been deactivated. Your class and attendance history has been preserved.";
            return RedirectToAction(nameof(Login));
        }

        private void TryDeleteStoredPicture(string? url)
        {
            if (string.IsNullOrEmpty(url)) return;
            var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            foreach (var folder in new[] { "profile-pictures", "profiles" })
            {
                var prefix = $"/uploads/{folder}/";
                if (!url.StartsWith(prefix, StringComparison.Ordinal)) continue;
                var name = url[prefix.Length..];
                // Only files with a local, single-segment image name in our upload folders.
                if (string.IsNullOrEmpty(name) || name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 ||
                    Path.GetFileName(name) != name ||
                    Path.GetExtension(name).ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png" or ".webp"))
                    return;

                TryDeleteFile(Path.Combine(webRoot, "uploads", folder, name));
                return;
            }
        }

        private void TryDeleteFile(string? path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                System.IO.File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning("Profile image cleanup failed. Error type: {ErrorType}", ex.GetType().Name);
            }
        }
    }
}
