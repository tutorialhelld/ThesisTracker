using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize]
    public class PanelistsController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public PanelistsController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private async Task<CapstoneProject?> FindProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            var project = await _context.CapstoneProjects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null) return null;

            var allowed = User.IsInRole("Administrator")
                || (User.IsInRole("Faculty") && project.AdviserId == CurrentUserId)
                || project.OwnerId == CurrentUserId
                || await _context.ProjectMembers.AnyAsync(m => m.CapstoneProjectId == project.Id && m.StudentId == CurrentUserId);
            if (!allowed) return null;

            return project;
        }

        private async Task<Panelist?> FindPanelistAsync(int? id)
        {
            if (id == null) return null;

            var panelist = await _context.Panelists.FindAsync(id);
            if (panelist == null) return null;

            var project = await FindProjectAsync(panelist.CapstoneProjectId);
            return project == null ? null : panelist;
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            ViewData["Project"] = project;
            ViewData["AdviserEmail"] = project.AdviserId == null
                ? null
                : await _context.Users
                    .Where(u => u.Id == project.AdviserId)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync();

            var panelists = await _context.Panelists
                .Where(p => p.CapstoneProjectId == project.Id)
                .OrderBy(p => p.FullName)
                .ToListAsync();

            return View(panelists);
        }

        [HttpGet]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Create(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            return View(new Panelist { CapstoneProjectId = project.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Create(
            [Bind("CapstoneProjectId,FullName,Role,Email")] Panelist panelist)
        {
            var project = await FindProjectAsync(panelist.CapstoneProjectId);
            if (project == null) return NotFound();

            if (!Panelist.Roles.Contains(panelist.Role))
                ModelState.AddModelError(nameof(panelist.Role), "Please select a valid role.");

            if (!ModelState.IsValid)
                return View(panelist);

            _context.Add(panelist);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Panelist added.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        [HttpGet]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            var panelist = await FindPanelistAsync(id);
            if (panelist == null) return NotFound();

            return View(panelist);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,FullName,Role,Email")] Panelist input)
        {
            if (id != input.Id) return NotFound();

            var panelist = await FindPanelistAsync(id);
            if (panelist == null) return NotFound();

            if (!Panelist.Roles.Contains(input.Role))
                ModelState.AddModelError(nameof(input.Role), "Please select a valid role.");

            if (!ModelState.IsValid)
            {
                input.CapstoneProjectId = panelist.CapstoneProjectId;
                return View(input);
            }

            panelist.FullName = input.FullName;
            panelist.Role = input.Role;
            panelist.Email = input.Email;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Panelist updated.";
            return RedirectToAction(nameof(Index), new { projectId = panelist.CapstoneProjectId });
        }

        [HttpGet]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            var panelist = await FindPanelistAsync(id);
            if (panelist == null) return NotFound();

            return View(panelist);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty,Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var panelist = await FindPanelistAsync(id);
            if (panelist == null) return NotFound();

            var projectId = panelist.CapstoneProjectId;

            _context.Panelists.Remove(panelist);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Panelist deleted.";
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }
}