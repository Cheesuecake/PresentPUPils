
using PresentPUPils.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    public class ProfessorController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public ProfessorController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.ProfessorName = user.FullName;
            ViewBag.AccountName = user.FullName;

            var classes = await _context.ClassSections
                .Where(c => c.ProfessorId == user.Id && !c.IsArchived)
                .ToListAsync();

            return View(classes);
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

            // Only the professor who owns the class can archive it.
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

            // Soft delete: hide it from the dashboard without permanently removing records.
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
                    .ThenInclude(e => e.User)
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
                    .Where(e => e.User != null)
                    .Select(e => e.User!)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .ToList(),
                AttendanceSessions = classSection.AttendanceSessions
                    .OrderByDescending(s => s.SessionDate)
                    .ToList(),
                ProfessorName = classSection.Professor?.FullName ?? user.FullName
            };

            return View("~/Views/Professor/AttendanceFolder.cshtml", viewModel);
        }

        // TEMPORARY: Attendance Record design preview
        [HttpGet]
        public IActionResult AttendanceRecord()
        {
            return View("~/Views/Professor/AttendanceRecord.cshtml");
        }
    }
}
