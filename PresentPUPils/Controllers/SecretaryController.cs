using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;
using PresentPUPils.Services;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles  = "Secretary")]
    public class SecretaryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWarningStatusService _warningStatusService;

        public SecretaryController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWarningStatusService warningStatusService)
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

            var query = _context.ClassEnrollments.Include(e => e.ClassSection).Where(e => e.StudentId == userId && e.ClassSection != null && !e.ClassSection.IsArchived);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(e => e.ClassSection!.SubjectName.Contains(term) || e.ClassSection.Section.Contains(term) || e.ClassSection.ClassCode.Contains(term) || (e.ClassSection.Course != null && e.ClassSection.Course.Contains(term)));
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

            var enrollment = await _context.ClassEnrollments.Include(e => e.ClassSection).ThenInclude(c => c!.Professor).FirstOrDefaultAsync(e => e.ClassSectionId == classId && e.StudentId == userId);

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

            return View("~/Views/Student/SecretaryClasses.cshtml", sessions);
        }

        public async Task<IActionResult> SessionDetails(int sessionId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var session = await _context.AttendanceSessions.Include(s => s.ClassSection).ThenInclude(c => c!.Professor).FirstOrDefaultAsync(s => s.Id == sessionId);

            if (session == null || session.ClassSection == null)
            {
                return NotFound();
            }

            var secretaryEnrollment = await _context.ClassEnrollments.FirstOrDefaultAsync(e => e.ClassSectionId == session.ClassSectionId && e.StudentId == userId);

            if (secretaryEnrollment == null || !secretaryEnrollment.IsSecretary)
            {
                return Forbid();
            }

            var enrollments = await _context.ClassEnrollments.Include(e => e.Student).Where(e => e.ClassSectionId == session.ClassSectionId).OrderBy(e => e.Student!.LastName).ToListAsync();

            var existingRecords = await _context.AttendanceRecords.Where(r => r.AttendanceSessionId == sessionId).ToDictionaryAsync(r => r.StudentId);

            ViewBag.Session = session;
            ViewBag.ClassSection = session.ClassSection;
            ViewBag.RecordsMap = existingRecords;
            ViewBag.Statuses = await _context.AttendanceStatuses.Where(s => s.ClassSectionId == session.ClassSectionId).ToDictionaryAsync(s => s.StudentId);

            return View("~/Views/Student/SecretaryAttendance.cshtml", enrollments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFolder(int classId, DateTime sessionDate)
        {
            var userId = _userManager.GetUserId(User);

            var isSecretary = await _context.ClassEnrollments.AnyAsync(e => e.ClassSectionId == classId && e.StudentId == userId && e.IsSecretary);
            if (!isSecretary)
            {
                return Forbid();
            }

            var exists = await _context.AttendanceSessions.AnyAsync(s => s.ClassSectionId == classId && s.SessionDate.Date == sessionDate.Date);

            if (sessionDate == default || exists)
            {
                TempData["Error"] = exists ? "A folder for that date already exists." : "Please choose a date.";
            }
            else
            {
                _context.AttendanceSessions.Add(new AttendanceSessions { ClassSectionId = classId, SessionDate = sessionDate.Date });
                await _context.SaveChangesAsync();
                TempData["Success"] = "Folder added.";
            }

            return RedirectToAction(nameof(ManageSessions), new { classId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFolder(int sessionId)
        {
            var userId = _userManager.GetUserId(User);

            var session = await _context.AttendanceSessions.FirstOrDefaultAsync(s => s.Id == sessionId);
            if (session == null)
            {
                return NotFound();
            }

            var classId = session.ClassSectionId;

            var isSecretary = await _context.ClassEnrollments.AnyAsync(e => e.ClassSectionId == classId && e.StudentId == userId && e.IsSecretary);
            if (!isSecretary)
            {
                return Forbid();
            }

            var records = await _context.AttendanceRecords.Where(r => r.AttendanceSessionId == sessionId).ToListAsync();
            _context.AttendanceRecords.RemoveRange(records);
            _context.AttendanceSessions.Remove(session);
            await _context.SaveChangesAsync();

            var studentIds = await _context.ClassEnrollments.Where(e => e.ClassSectionId == classId).Select(e => e.StudentId).ToListAsync();
            foreach (var studentId in studentIds)
            {
                await _warningStatusService.RecalculateAndSaveAsync(studentId, classId);
            }

            TempData["Success"] = "Folder removed.";
            return RedirectToAction(nameof(ManageSessions), new { classId });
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkBulkAttendance(int sessionId, Dictionary<string, string> studentStatuses)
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

            if (studentStatuses == null || studentStatuses.Count == 0)
            {
                TempData["Error"] = "No attendance entries were submitted.";
                return RedirectToAction(nameof(SessionDetails), new { sessionId });
            }

            var enrolledStudentIds = await _context.ClassEnrollments.Where(e => e.ClassSectionId == session.ClassSectionId).Select(e => e.StudentId).ToHashSetAsync();

            var existingRecords = await _context.AttendanceRecords.Where(r => r.AttendanceSessionId == sessionId).ToDictionaryAsync(r => r.StudentId);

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
                await _warningStatusService.RecalculateAndSaveAsync(studentId, session.ClassSectionId);
            }

            TempData["Success"] = $"Saved attendance for {updatedStudentIds.Count} student(s).";
            return RedirectToAction(nameof(SessionDetails), new { sessionId });
        }
    }
}