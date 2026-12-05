using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Secretary")]
    public class SecretaryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SecretaryController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
            _context = context;
            _userManager = userManager;
    }

    public async Task<IActionResult> Index (string? search)
        {
            var userId = _userManager.GetUserId(User)!;
            var assignedClasses = await _context.ClassEnrollments.Where(e => e.UserId == userId && e.ClassSection != null && !e.ClassSection.IsArchived).Select(equals => equals.ClassSection!).ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                assignedClasses = assignedClasses.Where(c => c.SubjectName.Contains(search, StringComparison.OrdinalIgnoreCase) || c.Section.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return View(assignedClasses);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttendance(int sessionId, int studentId, string status)
        {
            var record = await _context.AttendanceRecords.FirstOrDefaultAsync(a => a.AttendanceSessionId == sessionId && a.Student == StudentId);

            if (record == null)
            {

                record = new AttendanceRecord
                {
                    AttendanceSessionId = sessionId,
                    StudentId = studentId,
                    Date = DateTime.UtcNow.Date,
                    Status = status
                };
                _context.AttendanceRecords.Add(record);

            }
            else
            {
                record.Status = status;
                record.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
