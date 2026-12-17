
using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Student,Secretary")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWarningStatusService _warningStatusService;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public StudentController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWarningStatusService warningStatusService,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _warningStatusService = warningStatusService;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var userId = user.Id;

            var query = _context.ClassEnrollments
                .Include(e => e.ClassSection)
                    .ThenInclude(c => c!.Professor)
                .Where(e => e.StudentId == userId &&
                            e.ClassSection != null &&
                            !e.ClassSection.IsArchived);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();

                query = query.Where(e =>
                    e.ClassSection!.SubjectName.Contains(term) ||
                    e.ClassSection.Section.Contains(term) ||
                    e.ClassSection.ClassCode.Contains(term) ||
                    (e.ClassSection.Course != null &&
                     e.ClassSection.Course.Contains(term)));
            }

            var enrollments = await query.ToListAsync();

            var statusMap = await _context.AttendanceStatuses
                .Where(s => s.StudentId == userId)
                .ToDictionaryAsync(s => s.ClassSectionId);

            ViewBag.StatusMap = statusMap;
            ViewBag.FirstName = user.FirstName;
            ViewBag.FullName = user.FullName;
            ViewBag.ProfilePictureUrl = user.ProfilePictureUrl;

            return View("StudentPage", enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinClass(string classCode)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            if (string.IsNullOrWhiteSpace(classCode))
            {
                TempData["Error"] = "Please enter a valid class code.";
                return RedirectToAction(nameof(Index));
            }

            var normalizedCode = classCode.Trim();

            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(c =>
                    c.ClassCode == normalizedCode && !c.IsArchived);

            if (classSection == null)
            {
                TempData["Error"] = "Class not found or is archived.";
                return RedirectToAction(nameof(Index));
            }

            var alreadyEnrolled = await _context.ClassEnrollments
                .AnyAsync(e =>
                    e.ClassSectionId == classSection.Id &&
                    e.StudentId == userId);

            if (alreadyEnrolled)
            {
                TempData["Error"] = "You are already enrolled in this class.";
                return RedirectToAction(nameof(Index));
            }

            _context.ClassEnrollments.Add(new ClassEnrollment
            {
                ClassSectionId = classSection.Id,
                StudentId = userId,
                IsSecretary = false
            });

            await _context.SaveChangesAsync();

            await _warningStatusService.RecalculateAndSaveAsync(
                userId, classSection.Id);

            TempData["Success"] =
                $"Successfully joined {classSection.SubjectName} ({classSection.Section}).";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnenrollClass(int classId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var enrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e =>
                    e.ClassSectionId == classId &&
                    e.StudentId == userId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);

                var status = await _context.AttendanceStatuses
                    .FirstOrDefaultAsync(s =>
                        s.ClassSectionId == classId &&
                        s.StudentId == userId);

                if (status != null)
                    _context.AttendanceStatuses.Remove(status);

                await _context.SaveChangesAsync();

                TempData["Success"] = "You have unenrolled from the class.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Attendance(int classId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var enrollment = await _context.ClassEnrollments
                .Include(e => e.ClassSection)
                    .ThenInclude(c => c!.Professor)
                .FirstOrDefaultAsync(e =>
                    e.ClassSectionId == classId &&
                    e.StudentId == userId);

            if (enrollment == null || enrollment.ClassSection == null)
                return Forbid();

            var records = await _context.AttendanceRecords
                .Include(r => r.AttendanceSession)
                .Where(r => r.StudentId == userId &&
                            r.AttendanceSession != null &&
                            r.AttendanceSession.ClassSectionId == classId)
                .OrderByDescending(r => r.AttendanceSession!.SessionDate)
                .ToListAsync();

            var attendanceStatus =
                await _warningStatusService.RecalculateAndSaveAsync(
                    userId, classId);

            ViewBag.ClassSection = enrollment.ClassSection;
            ViewBag.AttendanceStatus = attendanceStatus;
            ViewBag.IsClassSecretary = enrollment.IsSecretary;

            var secretary = await _context.ClassEnrollments
                .Include(e => e.Student)
                .FirstOrDefaultAsync(e =>
                    e.ClassSectionId == classId && e.IsSecretary);

            ViewBag.SecretaryName =
                secretary?.Student?.FullName ?? "Not assigned";

            ViewBag.RunningStatus = records.ToDictionary(
                r => r.Id,
                r => _warningStatusService.Evaluate(
                    userId,
                    classId,
                    records.Where(x =>
                        x.AttendanceSession!.SessionDate <=
                        r.AttendanceSession!.SessionDate)
                ).StatusLabel
            );

            return View("StudentClasses", records);
        }

        public async Task<IActionResult> ClassList(int classId)
        {
            var userId = _userManager.GetUserId(User);

            var enrollment = await _context.ClassEnrollments
                .Include(e => e.ClassSection)
                    .ThenInclude(c => c!.Professor)
                .FirstOrDefaultAsync(e =>
                    e.ClassSectionId == classId &&
                    e.StudentId == userId);

            if (enrollment == null || enrollment.ClassSection == null)
                return Forbid();

            var roster = await _context.ClassEnrollments
                .Include(e => e.Student)
                .Where(e => e.ClassSectionId == classId)
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            ViewBag.ClassSection = enrollment.ClassSection;

            return View("StudentClassList", roster);
        }

        // PAGE ACTIONS

        public IActionResult StudentPage()
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult AccountSettings()
        {
            return View();
        }

        [HttpGet]
        public IActionResult DeleteAccount()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> EditAccountInformation()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            ViewBag.FirstName = user.FirstName;
            ViewBag.LastName = user.LastName;
            ViewBag.Faculty = user.Faculty;
            ViewBag.Section = user.Section;
            ViewBag.YearLevel = user.YearLevel;

            return View();
        }

        // CHANGE PASSWORD
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            // Validate empty inputs
            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["PasswordError"] =
                    "Please complete all password fields.";

                return RedirectToAction(nameof(EditAccountInformation));
            }

            // Verify current password first
            var isCurrentPasswordCorrect =
                await _userManager.CheckPasswordAsync(user, currentPassword);

            if (!isCurrentPasswordCorrect)
            {
                TempData["PasswordError"] =
                    "Current password is incorrect.";

                return RedirectToAction(nameof(EditAccountInformation));
            }

            // Verify new password confirmation
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] =
                    "New passwords do not match.";

                return RedirectToAction(nameof(EditAccountInformation));
            }

            // Update password only after successful validation
            var result = await _userManager.ChangePasswordAsync(
                user,
                currentPassword,
                newPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["PasswordSuccess"] =
                    "Password changed successfully.";
            }
            else
            {
                TempData["PasswordError"] =
                    string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(EditAccountInformation));
        }

        [HttpGet]
        public IActionResult ChangeProfilePicture()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeProfilePicture(
            IFormFile ProfilePicture,
            [FromServices] IWebHostEnvironment environment)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            if (ProfilePicture == null || ProfilePicture.Length == 0)
            {
                TempData["Error"] = "Please select a picture.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            const long maxFileSize = 5 * 1024 * 1024;

            if (ProfilePicture.Length > maxFileSize)
            {
                TempData["Error"] = "Image must not exceed 5 MB.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            var extension =
                Path.GetExtension(ProfilePicture.FileName).ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png")
            {
                TempData["Error"] = "Only JPG and PNG images are allowed.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            var webRoot = environment.WebRootPath
                ?? Path.Combine(environment.ContentRootPath, "wwwroot");

            var uploadsFolder = Path.Combine(
                webRoot,
                "uploads",
                "profile-pictures");

            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ProfilePicture.CopyToAsync(stream);
                }

                user.ProfilePictureUrl =
                    $"/uploads/profile-pictures/{fileName}";

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    System.IO.File.Delete(filePath);

                    TempData["Error"] =
                        "Unable to update your profile picture.";

                    return RedirectToAction(nameof(ChangeProfilePicture));
                }

                TempData["Success"] =
                    "Profile picture updated successfully!";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                TempData["Error"] =
                    "Something went wrong while uploading your picture.";

                return RedirectToAction(nameof(ChangeProfilePicture));
            }
        }

        public IActionResult StudentClasses()
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult StudentClassList()
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult SecretaryClasses()
        {
            return RedirectToAction(nameof(Index));
        }

        public IActionResult SecretaryAttendance()
        {
            return RedirectToAction(nameof(Index));
        }
    }
}
