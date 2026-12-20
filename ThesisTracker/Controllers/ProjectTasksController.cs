using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize]
    public class ProjectTasksController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public ProjectTasksController(ThesisTrackerContext context)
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

        private async Task<CapstoneProject?> FindOwnProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            return await _context.CapstoneProjects
                .FirstOrDefaultAsync(p => p.Id == projectId && p.OwnerId == CurrentUserId);
        }

        private async Task<ProjectTask?> FindOwnTaskAsync(int? id)
        {
            if (id == null) return null;

            var task = await _context.ProjectTasks.FindAsync(id);
            if (task == null) return null;

            var project = await FindOwnProjectAsync(task.CapstoneProjectId);
            return project == null ? null : task;
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            ViewData["Project"] = project;

            var tasks = await _context.ProjectTasks
                .Where(t => t.CapstoneProjectId == project.Id)
                .OrderBy(t => t.Id)
                .ToListAsync();

            return View(tasks);
        }

        private async Task<ProjectTask?> FindTaskToUpdateAsync(int id)
        {
            var task = await _context.ProjectTasks.FindAsync(id);
            if (task == null) return null;

            var project = await _context.CapstoneProjects.FirstOrDefaultAsync(p => p.Id == task.CapstoneProjectId);
            if (project == null) return null;

            var allowed = (User.IsInRole("Student") && project.OwnerId == CurrentUserId)
                || (User.IsInRole("Faculty") && project.AdviserId == CurrentUserId);

            return allowed ? task : null;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student,Faculty")]
        public async Task<IActionResult> Toggle(int id)
        {
            var task = await FindTaskToUpdateAsync(id);
            if (task == null) return NotFound();

            task.IsCompleted = !task.IsCompleted;
            task.CompletedAt = task.IsCompleted ? DateTime.Now : null;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { projectId = task.CapstoneProjectId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> AddSuggested(int projectId)
        {
            var project = await FindOwnProjectAsync(projectId);
            if (project == null) return NotFound();

            var existingTitles = await _context.ProjectTasks
                .Where(t => t.CapstoneProjectId == project.Id)
                .Select(t => t.Title)
                .ToListAsync();

            foreach (var title in ProjectTask.SuggestedTasks)
            {
                if (!existingTitles.Contains(title))
                {
                    _context.ProjectTasks.Add(new ProjectTask
                    {
                        CapstoneProjectId = project.Id,
                        Title = title
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Suggested tasks added.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(int? projectId)
        {
            var project = await FindOwnProjectAsync(projectId);
            if (project == null) return NotFound();

            return View(new ProjectTask { CapstoneProjectId = project.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(
            [Bind("CapstoneProjectId,Title,Description")] ProjectTask task)
        {
            var project = await FindOwnProjectAsync(task.CapstoneProjectId);
            if (project == null) return NotFound();

            if (!ModelState.IsValid)
                return View(task);

            _context.Add(task);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Task added.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(int? id)
        {
            var task = await FindOwnTaskAsync(id);
            if (task == null) return NotFound();

            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Title,Description")] ProjectTask input)
        {
            if (id != input.Id) return NotFound();

            var task = await FindOwnTaskAsync(id);
            if (task == null) return NotFound();

            if (!ModelState.IsValid)
            {
                input.CapstoneProjectId = task.CapstoneProjectId;
                return View(input);
            }

            task.Title = input.Title;
            task.Description = input.Description;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Task updated.";
            return RedirectToAction(nameof(Index), new { projectId = task.CapstoneProjectId });
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Delete(int? id)
        {
            var task = await FindOwnTaskAsync(id);
            if (task == null) return NotFound();

            return View(task);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var task = await FindOwnTaskAsync(id);
            if (task == null) return NotFound();

            var projectId = task.CapstoneProjectId;

            _context.ProjectTasks.Remove(task);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Task deleted.";
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }
}