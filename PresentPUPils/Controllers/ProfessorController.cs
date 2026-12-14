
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