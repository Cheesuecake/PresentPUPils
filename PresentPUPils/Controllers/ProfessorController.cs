using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Professor")]
    public class ProfessorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfessorController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var userId = _userManager.GetUserId(User);
            var query = _context.ClassSections.Where(c => c.ProfessorId == userId && !c.IsArchived);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c => c.SubjectName.Contains(search) || c.Section.Contains(search) || (c.Course != null && c.Course.Contains(search)));
            }

            return View(await query.ToListAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClass(string subjectName, string? course, string? yearLevel, string section, string? schedule)
        {
            var UserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(UserId))
            {
                return Challenge();
            }


            var classSection = new ClassSection
            {
                SubjectName = subjectName.Trim(),
                Course = course?.Trim(),
                YearLevel = yearLevel?.Trim(),
                Section = section.Trim(),
                Schedule = schedule?.Trim(),
                ClassCode = await GenerateUniqueClassCodeAsync(),
                ProfessorId = UserId
            };

            _context.ClassSections.Add(classSection);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteClass(int id)
        {
            var userId = _userManager.GetUserId(User);
            var classSection = await _context.ClassSections.FirstOrDefaultAsync(c => c.Id == id && c.ProfessorId == userId);

            if (classSection != null)
            {
                _context.ClassSections.Remove(classSection);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAttendanceFolder(int classId, DateTime sessionDate)
        {
            var exists = await _context.AttendanceSessions.AnyAsync(s => s.ClassSectionId == classId && s.SessionDate.Date == sessionDate.Date);

            if (!exists)
            {
                _context.AttendanceSessions.Add(new AttendanceSessions
                {
                    ClassSectionId = classId,
                    SessionDate = sessionDate.Date
                });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<string> GenerateUniqueClassCodeAsync()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz1234567890";
            var random = Random.Shared;

            while (true)
            {
                var code = new string(Enumerable.Range(0, 6).Select(_ => chars[random.Next(chars.Length)]).ToArray());
                if (!await _context.ClassSections.AnyAsync(c => c.ClassCode == code))
                    return code;
            }
        }



    }
}
