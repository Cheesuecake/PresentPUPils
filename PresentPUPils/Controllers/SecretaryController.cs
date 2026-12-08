using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Secretary")]
    public class SecretaryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWarningStatusService _warningStatusService;

        public SecretaryController(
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
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var query = _context.ClassEnrollments
                .Include(e => e.ClassSection)
                .Where(e => e.StudentId == userId && e.ClassSection != null && !e.ClassSection.IsArchived);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(e =>
                    e.ClassSection!.SubjectName.Contains(term) ||
                    e.ClassSection.Section.Contains(term) ||
                    e.ClassSection.ClassCode.Contains(term) ||
                    (e.ClassSection.Course != null && e.ClassSection.Course.Contains(term)));
            }

            return View(await query.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinClass(string classCode)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            if (string.IsNullOrWhiteSpace(classCode))
            {
                TempData["Error"] = "Please enter a valid class code.";
                return RedirectToAction(nameof(Index));
            }

            var normalizedCode = classCode.Trim();
            var classSection = await _context.ClassSections.FirstOrDefaultAsync(c => c.ClassCode == normalizedCode && !c.IsArchived);

            if (classSection == null)
            {
                TempData["Error"] = "Class not found or is archived.";
                return RedirectToAction(nameof(Index));
            }

            var alreadyEnrolled = await _context.ClassEnrollments.AnyAsync(e => e.ClassSectionId == classSection.Id && e.StudentId == userId);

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
            await _warningStatusService.RecalculateAndSaveAsync(userId, classSection.Id);

            TempData["Success"] = $"Joined {classSection.SubjectName} ({classSection.Section}).";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnenrollClass(int classId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var enrollment = await _context.ClassEnrollments.FirstOrDefaultAsync(e => e.ClassSectionId == classId && e.StudentId == userId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);

                var status = await _context.AttendanceStatuses.FirstOrDefaultAsync(s => s.ClassSectionId == classId && s.StudentId == userId);

                if (status != null)
                {
                    _context.AttendanceStatuses.Remove(status);
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "You have unenrolled from the class.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ManageSessions(int classId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var enrollment = await _context.ClassEnrollments.Include(e => e.ClassSection).FirstOrDefaultAsync(e => e.ClassSectionId == classId && e.StudentId == userId);

            if (enrollment == null || !enrollment.IsSecretary || enrollment.ClassSection == null)
            {
                return Forbid();
            }

            var sessions = await _context.AttendanceSessions.Where(s => s.ClassSectionId == classId).OrderByDescending(s => s.SessionDate).ToListAsync();

            var roster = await _context.ClassEnrollments.Include(e => e.Student).Where(e => e.ClassSectionId == classId).OrderBy(e => e.Student!.LastName).ToListAsync();

            var statuses = await _context.AttendanceStatuses.Where(s => s.ClassSectionId == classId).ToDictionaryAsync(s => s.StudentId);

            ViewBag.ClassSection = enrollment.ClassSection;
            ViewBag.Roster = roster;
            ViewBag.Statuses = statuses;

            return View(sessions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAttendance(int sessionId, string studentId, string status)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var session = await _context.AttendanceSessions.FirstOrDefaultAsync(s => s.Id == sessionId);

            if (session == null)
            {
                return NotFound();
            }

            var secretaryEnrollment = await _context.ClassEnrollments.FirstOrDefaultAsync(e => e.ClassSectionId == session.ClassSectionId && e.StudentId == userId);

            if (secretaryEnrollment == null || !secretaryEnrollment.IsSecretary)
            {
                return Forbid();
            }

            var normalizedStatus = status?.Trim();
            if (normalizedStatus is not ("Present" or "Absent" or "Late"))
            {
                TempData["Error"] = "Status must be Present, Absent, or Late.";
                return RedirectToAction(nameof(ManageSessions), new { classId = session.ClassSectionId });
            }

            var record = await _context.AttendanceRecords.FirstOrDefaultAsync(r => r.AttendanceSessionId == sessionId && r.StudentId == studentId);

            if (record == null)
            {
                _context.AttendanceRecords.Add(new AttendanceRecord
                {
                    AttendanceSessionId = sessionId,
                    StudentId = studentId,
                    Status = normalizedStatus
                });
            }
            else
            {
                record.Status = normalizedStatus;
            }

            await _context.SaveChangesAsync();

            var updatedStatus = await _warningStatusService.RecalculateAndSaveAsync(studentId, session.ClassSectionId);
            TempData["Success"] = $"Marked {normalizedStatus}. Student status: {updatedStatus.StatusLabel}.";

            return RedirectToAction(nameof(ManageSessions), new { classId = session.ClassSectionId });
        }
    }
}