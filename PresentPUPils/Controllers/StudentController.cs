using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Data;
using PresentPUPils.Models;
using System.Reflection.Metadata.Ecma335;

namespace PresentPUPils.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var userId = _userManager.GetUserId(User)!;
            var classes = await _context.ClassEnrollments.Where(e => e.UserId == userId && e.ClassSection != null && !e.ClassSection.IsArchived).Select(e => e.ClassSection!).ToListAsync();

            if (!string.IsNullOrWhiteSpace(search))
            {
                classes = classes.Where(c => c.SubjectName.Contains(search, StringComparison.OrdinalIgnoreCase) || c.Section.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return View(classes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinClass(string classCode)
        {
                var userId = _userManager.GetUserId(User)!;
            var classSection = await _context.ClassSections.FirstOrDefaultAsync(c => c.ClassCode == classCode.Trim() && !c.IsArchived);

                if (classSection != null)
            {
                var alreadyEnrolled = await _context.ClassEnrollments.AnyAsync(e => e.ClassSectionId == classSection.Id && e.UserId == userId);

                if (!alreadyEnrolled)
                {
                    _context.ClassEnrollments.Add(new ClassEnrollment
                    {
                        ClassSectionId = classSection.Id,
                        UserId = userId
                    });
                    await _context.SaveChangesAsync();
                }
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnenrollClass(int classId)
        {
            var userId = _userManager.GetUserId(User)!;
            var enrollment = await _context.ClassEnrollments.FirstOrDefaultAsync(e => e.ClassSectionId == classId && e.UserId == userId);

            if (enrollment != null)
            {
                _context.ClassEnrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
