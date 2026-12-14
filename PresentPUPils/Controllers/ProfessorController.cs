
using PresentPUPils.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.IO;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWarningStatusService _warningStatusService;

        public ProfessorController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWarningStatusService warningStatusService)
        {
            _context = context;
            _userManager = userManager;
            _warningStatusService = warningStatusService;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            ViewBag.ProfessorName = user.FullName;
            ViewBag.AccountName = user.FullName;
            ViewBag.ProfilePictureUrl = user.ProfilePictureUrl;

            var query = _context.ClassSections
                .Where(c => c.ProfessorId == user.Id && !c.IsArchived);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(c =>
                    c.SubjectName.Contains(term) ||
                    c.Section.Contains(term) ||
                    (c.Course != null && c.Course.Contains(term)));
            }

            return View(await query.ToListAsync());
        }

        // PROFESSOR ACCOUNT SETTINGS
        [HttpGet]
        public async Task<IActionResult> AccountSettings()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            ViewBag.FullName = user.FullName;
            ViewBag.Role = "Professor";
            ViewBag.Program = user.Program ?? "Not specified";
            ViewBag.ProfilePictureUrl = user.ProfilePictureUrl;
            ViewBag.AccountController = "Professor";

            return View("~/Views/Student/AccountSettings.cshtml");
        }

        [HttpGet]
        public async Task<IActionResult> EditAccountInformation()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            ViewBag.FullName = user.FullName;
            ViewBag.Email = user.Email;
            ViewBag.Role = "Professor";
            ViewBag.Program = user.Program ?? "";

            return View("~/Views/Student/EditAccountInformation.cshtml");
        }

        // CHANGE PROFILE PICTURE - GET
        [HttpGet]
        public IActionResult ChangeProfilePicture()
        {
            ViewBag.AccountController = "Professor";
            return View("~/Views/Student/ChangeProfilePicture.cshtml");
        }

        // CHANGE PROFILE PICTURE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeProfilePicture(
            IFormFile ProfilePicture,
            [FromServices] IWebHostEnvironment environment)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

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

            var extension = Path.GetExtension(ProfilePicture.FileName).ToLowerInvariant();

            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                TempData["Error"] = "Only JPG and PNG images are allowed.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }

            var webRoot = environment.WebRootPath
                ?? Path.Combine(environment.ContentRootPath, "wwwroot");

            var uploadsFolder = Path.Combine(webRoot, "uploads", "profile-pictures");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ProfilePicture.CopyToAsync(stream);
                }

                user.ProfilePictureUrl = $"/uploads/profile-pictures/{fileName}";

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    System.IO.File.Delete(filePath);
                    TempData["Error"] = "Unable to update your profile picture.";
                    return RedirectToAction(nameof(ChangeProfilePicture));
                }

                TempData["Success"] = "Profile picture updated successfully!";
                return RedirectToAction(nameof(AccountSettings));
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                TempData["Error"] = "Something went wrong while uploading your picture.";
                return RedirectToAction(nameof(ChangeProfilePicture));
            }
        }

        // DELETE ACCOUNT - GET (shared Student view)
        [HttpGet]
        public IActionResult DeleteAccount()
        {
            ViewBag.AccountController = "Professor";
            return View("~/Views/Student/DeleteAccount.cshtml");
        }
        public async Task<IActionResult> ClassDetails(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(c => c.Id == id && c.ProfessorId == userId);

            if (classSection == null)
            {
                return NotFound();
            }

            var enrollments = await _context.ClassEnrollments
                .Include(e => e.Student)
                .Where(e => e.ClassSectionId == id)
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            var statuses = await _context.AttendanceStatuses
                .Where(s => s.ClassSectionId == id)
                .ToDictionaryAsync(s => s.StudentId);

            var sessions = await _context.AttendanceSessions
                .Where(s => s.ClassSectionId == id)
                .OrderByDescending(s => s.SessionDate)
                .ToListAsync();

            ViewBag.ClassSection = classSection;
            ViewBag.Statuses = statuses;
            ViewBag.Sessions = sessions;

            return View(enrollments);
        }

        public async Task<IActionResult> SessionDetails(int sessionId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var session = await _context.AttendanceSessions
                .Include(s => s.ClassSection)
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.ClassSection != null &&
                    s.ClassSection.ProfessorId == userId);

            if (session == null)
            {
                return NotFound();
            }

            var enrollments = await _context.ClassEnrollments
                .Include(e => e.Student)
                .Where(e => e.ClassSectionId == session.ClassSectionId)
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            var existingRecords = await _context.AttendanceRecords
                .Where(r => r.AttendanceSessionId == sessionId)
                .ToDictionaryAsync(r => r.StudentId);

            ViewBag.Session = session;
            ViewBag.ClassSection = session.ClassSection;
            ViewBag.RecordsMap = existingRecords;

            return View(enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClass(
            string subjectName,
            string? course,
            string? yearLevel,
            string section,
            string schedule)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(subjectName) ||
                string.IsNullOrWhiteSpace(section) ||
                string.IsNullOrWhiteSpace(schedule))
            {
                TempData["ClassError"] = "Please complete all required fields.";
                return RedirectToAction("Index");
            }

            string classCode;

            do
            {
                classCode = Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, 8)
                    .ToUpperInvariant();
            }
            while (await _context.ClassSections
                .AnyAsync(c => c.ClassCode == classCode));

            var newClass = new ClassSection
            {
                SubjectName = subjectName.Trim(),
                Course = course?.Trim(),
                YearLevel = yearLevel?.Trim(),
                Section = section.Trim(),
                Schedule = schedule.Trim(),
                ClassCode = classCode,
                ProfessorId = user.Id,
                IsArchived = false
            };

            _context.ClassSections.Add(newClass);
            await _context.SaveChangesAsync();

            TempData["ClassSuccess"] = true;
            TempData["GeneratedClassCode"] = classCode;

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAttendanceFolder(int classId, DateTime sessionDate)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var ownedClass = await _context.ClassSections
                .FirstOrDefaultAsync(c => c.Id == classId && c.ProfessorId == userId);

            if (ownedClass == null)
            {
                return Forbid();
            }

            var exists = await _context.AttendanceSessions
                .AnyAsync(s => s.ClassSectionId == classId &&
                               s.SessionDate.Date == sessionDate.Date);

            if (!exists)
            {
                _context.AttendanceSessions.Add(new AttendanceSessions
                {
                    ClassSectionId = classId,
                    SessionDate = sessionDate.Date
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(AttendanceFolder),
                new { classCode = ownedClass.ClassCode });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttendanceFolder(int sessionId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var session = await _context.AttendanceSessions
                .Include(s => s.ClassSection)
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.ClassSection != null &&
                    s.ClassSection.ProfessorId == userId);

            if (session == null)
            {
                return NotFound();
            }

            int classId = session.ClassSectionId;

            var sessionRecords = await _context.AttendanceRecords
                .Where(r => r.AttendanceSessionId == sessionId)
                .ToListAsync();

            _context.AttendanceRecords.RemoveRange(sessionRecords);
            _context.AttendanceSessions.Remove(session);

            await _context.SaveChangesAsync();

            var studentIds = await _context.ClassEnrollments
                .Where(e => e.ClassSectionId == classId)
                .Select(e => e.StudentId)
                .ToListAsync();

            foreach (var studentId in studentIds)
            {
                await _warningStatusService.RecalculateAndSaveAsync(studentId, classId);
            }

            TempData["Success"] = "Attendance folder deleted and warning statuses updated.";

            return RedirectToAction(nameof(ClassDetails), new { id = classId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkBulkAttendance(
            int sessionId,
            Dictionary<string, string> studentStatuses)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var session = await _context.AttendanceSessions
                .Include(s => s.ClassSection)
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.ClassSection != null &&
                    s.ClassSection.ProfessorId == userId);

            if (session == null)
            {
                return NotFound();
            }

            if (studentStatuses == null || studentStatuses.Count == 0)
            {
                TempData["Error"] = "No attendance entries were submitted.";
                return RedirectToAction(nameof(AttendanceRecord), new { sessionId });
            }

            var enrolledStudentIds = await _context.ClassEnrollments
                .Where(e => e.ClassSectionId == session.ClassSectionId)
                .Select(e => e.StudentId)
                .ToHashSetAsync();

            var existingRecords = await _context.AttendanceRecords
                .Where(r => r.AttendanceSessionId == sessionId)
                .ToDictionaryAsync(r => r.StudentId);

            var updatedStudentIds = new List<string>();

            foreach (var entry in studentStatuses)
            {
                string studentId = entry.Key;
                string normalizedStatus = entry.Value?.Trim() ?? string.Empty;

                if (!enrolledStudentIds.Contains(studentId))
                {
                    continue;
                }

                if (normalizedStatus is not ("Present" or "Absent" or "Late"))
                {
                    continue;
                }

                if (existingRecords.TryGetValue(studentId, out var existingRecord))
                {
                    existingRecord.Status = normalizedStatus;
                }
                else
                {
                    _context.AttendanceRecords.Add(new AttendanceRecord
                    {
                        AttendanceSessionId = sessionId,
                        StudentId = studentId,
                        Status = normalizedStatus
                    });
                }

                updatedStudentIds.Add(studentId);
            }

            await _context.SaveChangesAsync();

            foreach (var studentId in updatedStudentIds)
            {
                await _warningStatusService.RecalculateAndSaveAsync(
                    studentId, session.ClassSectionId);
            }

            TempData["Success"] =
                $"Saved attendance for {updatedStudentIds.Count} student(s).";

            return RedirectToAction(nameof(AttendanceRecord), new { sessionId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteClass(string classCode)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(classCode))
            {
                TempData["ClassDeleteError"] = "Please select a class to delete.";
                return RedirectToAction("Index");
            }

            var classToDelete = await _context.ClassSections
                .FirstOrDefaultAsync(c =>
                    c.ClassCode == classCode &&
                    c.ProfessorId == user.Id &&
                    !c.IsArchived);

            if (classToDelete == null)
            {
                TempData["ClassDeleteError"] = "The selected class could not be found.";
                return RedirectToAction("Index");
            }

            classToDelete.IsArchived = true;
            await _context.SaveChangesAsync();

            TempData["ClassDeleted"] = true;

            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> AttendanceFolder(string classCode)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(classCode))
            {
                return RedirectToAction("Index");
            }

            var classSection = await _context.ClassSections
                .Include(c => c.Professor)
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .Include(c => c.AttendanceSessions)
                .FirstOrDefaultAsync(c =>
                    c.ClassCode == classCode &&
                    c.ProfessorId == user.Id &&
                    !c.IsArchived);

            if (classSection == null)
            {
                return NotFound();
            }

            var viewModel = new ProfessorAttendanceFolderViewModel
            {
                Class = classSection,
                Students = classSection.Enrollments
                    .Where(e => e.Student != null)
                    .Select(e => e.Student!)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .ToList(),

                AttendanceSessions = classSection.AttendanceSessions
                    .OrderByDescending(s => s.SessionDate)
                    .ToList(),

                ProfessorName = classSection.Professor?.FullName ?? user.FullName,

                SecretaryName = classSection.Enrollments
                    .FirstOrDefault(e => e.IsSecretary)?.Student?.FullName ?? "Not assigned"
            };

            return View("~/Views/Professor/AttendanceFolder.cshtml", viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> AttendanceRecord(int sessionId)
        {
            var userId = _userManager.GetUserId(User);

            var session = await _context.AttendanceSessions
                .Include(s => s.ClassSection)
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.ClassSection != null &&
                    s.ClassSection.ProfessorId == userId);

            if (session == null)
            {
                return NotFound();
            }

            var enrollments = await _context.ClassEnrollments
                .Include(e => e.Student)
                .Where(e => e.ClassSectionId == session.ClassSectionId)
                .OrderBy(e => e.Student!.LastName)
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);

            ViewBag.Session = session;
            ViewBag.ProfessorName = user?.FullName;

            ViewBag.Records = await _context.AttendanceRecords
                .Where(r => r.AttendanceSessionId == sessionId)
                .ToDictionaryAsync(r => r.StudentId);

            ViewBag.Statuses = await _context.AttendanceStatuses
                .Where(s => s.ClassSectionId == session.ClassSectionId)
                .ToDictionaryAsync(s => s.StudentId);

            return View(enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditClass(
            int classId,
            string? course,
            string? yearSection,
            string? schedule)
        {
            var userId = _userManager.GetUserId(User);

            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(c =>
                    c.Id == classId &&
                    c.ProfessorId == userId &&
                    !c.IsArchived);

            if (classSection == null)
            {
                return NotFound();
            }

            var parts = (yearSection ?? "").Split(
                '/', 2, StringSplitOptions.TrimEntries);

            course = course?.Trim();
            schedule = schedule?.Trim();

            if (string.IsNullOrEmpty(course) ||
                string.IsNullOrEmpty(schedule) ||
                parts.Length != 2 ||
                parts[0].Length == 0 ||
                parts[1].Length == 0 ||
                course.Length > 100 ||
                schedule.Length > 150 ||
                parts[0].Length > 50 ||
                parts[1].Length > 50)
            {
                TempData["Error"] =
                    "Complete all fields. Write Year - Section like: 2nd Year / 1";
            }
            else
            {
                classSection.Course = course;
                classSection.YearLevel = parts[0];
                classSection.Section = parts[1];
                classSection.Schedule = schedule;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Class information updated.";
            }

            return RedirectToAction(
                nameof(AttendanceFolder),
                new { classCode = classSection.ClassCode });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSecretary(int classId, string studentId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(c => c.Id == classId && c.ProfessorId == userId);

            if (classSection == null)
            {
                return Forbid();
            }

            var enrollments = await _context.ClassEnrollments
                .Where(e => e.ClassSectionId == classId)
                .ToListAsync();

            var targetEnrollment = enrollments
                .FirstOrDefault(e => e.StudentId == studentId);

            if (targetEnrollment == null)
            {
                TempData["Error"] = "Student is not enrolled in this class.";

                return RedirectToAction(
                    nameof(AttendanceFolder),
                    new { classCode = classSection.ClassCode });
            }

            foreach (var item in enrollments)
            {
                item.IsSecretary = (item.StudentId == studentId);
            }

            var studentUser = await _userManager.FindByIdAsync(studentId);

            if (studentUser != null &&
                !await _userManager.IsInRoleAsync(studentUser, "Secretary"))
            {
                await _userManager.AddToRoleAsync(studentUser, "Secretary");
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Class secretary assigned successfully.";

            return RedirectToAction(
                nameof(AttendanceFolder),
                new { classCode = classSection.ClassCode });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int classId, string studentId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var ownedClass = await _context.ClassSections
                .FirstOrDefaultAsync(c => c.Id == classId && c.ProfessorId == userId);

            if (ownedClass == null)
            {
                return Forbid();
            }

            var enrollment = await _context.ClassEnrollments
                .FirstOrDefaultAsync(e =>
                    e.ClassSectionId == classId &&
                    e.StudentId == studentId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);

                var status = await _context.AttendanceStatuses
                    .FirstOrDefaultAsync(s =>
                        s.ClassSectionId == classId &&
                        s.StudentId == studentId);

                if (status != null)
                {
                    _context.AttendanceStatuses.Remove(status);
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Student removed from the class.";
            }

            return RedirectToAction(
                nameof(AttendanceFolder),
                new { classCode = ownedClass.ClassCode });
        }
    }
}
