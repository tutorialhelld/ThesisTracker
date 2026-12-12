using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize(Roles = "Faculty")]
    public class GroupsController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public GroupsController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.CapstoneProjects.Include(p => p.Owner).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => p.Title.Contains(s)
                    || (p.GroupMembers != null && p.GroupMembers.Contains(s))
                    || (p.Owner != null && p.Owner.FullName.Contains(s)));
            }

            ViewData["Search"] = search;
            ViewData["CurrentUserId"] = CurrentUserId;

            var groups = await query
                .OrderBy(p => p.AdviserId != null)  
                .ThenBy(p => p.Title)
                .ToListAsync();

            return View(groups);
        }

        private async Task LoadAdvisersAsync(int? selectedId)
        {
            var advisers = await _context.Users
                .Where(u => u.Role == "Faculty")
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewData["Advisers"] = new SelectList(advisers, "Id", "FullName", selectedId);
        }

        [HttpGet]
        public async Task<IActionResult> Assign(int? id)
        {
            if (id == null) return NotFound();

            var project = await _context.CapstoneProjects.Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            await LoadAdvisersAsync(project.AdviserId);
            return View(project);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(int id, int? adviserId)
        {
            var project = await _context.CapstoneProjects.Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            var adviser = adviserId == null ? null : await _context.Users
                .FirstOrDefaultAsync(u => u.Id == adviserId && u.Role == "Faculty");

            if (adviser == null)
            {
                ModelState.AddModelError("adviserId", "Please select a faculty adviser.");
                await LoadAdvisersAsync(project.AdviserId);
                return View(project);
            }

            project.AdviserId = adviser.Id;
            project.AdviserName = adviser.FullName;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Adviser assigned: " + adviser.FullName + ".";
            return RedirectToAction(nameof(Index));
        }
    }
}