using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    // Students: add, edit and delete deadlines of their OWN projects.
    // Faculty instructors: view the deadlines of every project (read only).
    [Authorize]
    public class DeadlinesController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public DeadlinesController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // Project the user may LOOK at: students their own, faculty all
        private async Task<CapstoneProject?> FindProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            var project = await _context.CapstoneProjects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null) return null;
            if (!User.IsInRole("Faculty") && project.OwnerId != CurrentUserId) return null;

            return project;
        }

        // Project the user may CHANGE: only the student who owns it
        private async Task<CapstoneProject?> FindOwnProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            return await _context.CapstoneProjects
                .FirstOrDefaultAsync(p => p.Id == projectId && p.OwnerId == CurrentUserId);
        }

        // Deadline of one of the student's OWN projects
        private async Task<Deadline?> FindOwnDeadlineAsync(int? id)
        {
            if (id == null) return null;

            var deadline = await _context.Deadlines.FindAsync(id);
            if (deadline == null) return null;

            var project = await FindOwnProjectAsync(deadline.CapstoneProjectId);
            return project == null ? null : deadline;
        }

        // READ (list) - students and faculty
        public async Task<IActionResult> Index(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            ViewData["Project"] = project;

            var deadlines = await _context.Deadlines
                .Where(d => d.CapstoneProjectId == project.Id)
                .OrderBy(d => d.DueDate)
                .ToListAsync();

            return View(deadlines);
        }

        // CREATE
        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(int? projectId)
        {
            var project = await FindOwnProjectAsync(projectId);
            if (project == null) return NotFound();

            return View(new Deadline
            {
                CapstoneProjectId = project.Id,
                DueDate = DateTime.Today.AddDays(7)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(
            [Bind("CapstoneProjectId,Title,DueDate,Notes")] Deadline deadline)
        {
            var project = await FindOwnProjectAsync(deadline.CapstoneProjectId);
            if (project == null) return NotFound();

            if (deadline.DueDate.Year < 2000)
                ModelState.AddModelError(nameof(deadline.DueDate), "Please enter a valid due date.");

            if (!ModelState.IsValid)
                return View(deadline);

            _context.Add(deadline);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Deadline added.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        // UPDATE
        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(int? id)
        {
            var deadline = await FindOwnDeadlineAsync(id);
            if (deadline == null) return NotFound();

            return View(deadline);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Title,DueDate,Notes")] Deadline input)
        {
            if (id != input.Id) return NotFound();

            var deadline = await FindOwnDeadlineAsync(id);
            if (deadline == null) return NotFound();

            if (input.DueDate.Year < 2000)
                ModelState.AddModelError(nameof(input.DueDate), "Please enter a valid due date.");

            if (!ModelState.IsValid)
            {
                input.CapstoneProjectId = deadline.CapstoneProjectId;
                return View(input);
            }

            deadline.Title = input.Title;
            deadline.DueDate = input.DueDate;
            deadline.Notes = input.Notes;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Deadline updated.";
            return RedirectToAction(nameof(Index), new { projectId = deadline.CapstoneProjectId });
        }

        // DELETE (confirmation page, then the real delete)
        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Delete(int? id)
        {
            var deadline = await FindOwnDeadlineAsync(id);
            if (deadline == null) return NotFound();

            return View(deadline);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var deadline = await FindOwnDeadlineAsync(id);
            if (deadline == null) return NotFound();

            var projectId = deadline.CapstoneProjectId;

            _context.Deadlines.Remove(deadline);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Deadline deleted.";
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }
}