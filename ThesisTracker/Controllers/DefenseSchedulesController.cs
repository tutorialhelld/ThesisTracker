using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    // Administrator: set, edit and delete defense schedules.
    // Students: view the schedules of their OWN projects. Faculty: view all (read only).
    [Authorize]
    public class DefenseSchedulesController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public DefenseSchedulesController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // Project the user may access: students their own, faculty and administrator all
        private async Task<CapstoneProject?> FindProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            var project = await _context.CapstoneProjects.FirstOrDefaultAsync(p => p.Id == projectId);
            if (project == null) return null;
            if (!(User.IsInRole("Faculty") || User.IsInRole("Administrator")) && project.OwnerId != CurrentUserId) return null;

            return project;
        }

        // Schedule whose project the user may access
        private async Task<DefenseSchedule?> FindScheduleAsync(int? id)
        {
            if (id == null) return null;

            var schedule = await _context.DefenseSchedules.FindAsync(id);
            if (schedule == null) return null;

            var project = await FindProjectAsync(schedule.CapstoneProjectId);
            return project == null ? null : schedule;
        }

        // READ (list) - everyone with access to the project
        public async Task<IActionResult> Index(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            ViewData["Project"] = project;

            var schedules = await _context.DefenseSchedules
                .Where(d => d.CapstoneProjectId == project.Id)
                .OrderBy(d => d.ScheduledAt)
                .ToListAsync();

            return View(schedules);
        }

        // CREATE - administrator only
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            return View(new DefenseSchedule
            {
                CapstoneProjectId = project.Id,
                ScheduledAt = DateTime.Today.AddDays(14).AddHours(9)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(
            [Bind("CapstoneProjectId,DefenseType,ScheduledAt,Venue,Notes")] DefenseSchedule schedule)
        {
            var project = await FindProjectAsync(schedule.CapstoneProjectId);
            if (project == null) return NotFound();

            if (!DefenseSchedule.Types.Contains(schedule.DefenseType))
                ModelState.AddModelError(nameof(schedule.DefenseType), "Please select a valid defense type.");

            if (schedule.ScheduledAt.Year < 2000)
                ModelState.AddModelError(nameof(schedule.ScheduledAt), "Please enter a valid date and time.");

            if (!ModelState.IsValid)
                return View(schedule);

            _context.Add(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Defense schedule saved.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        // UPDATE - administrator only
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            var schedule = await FindScheduleAsync(id);
            if (schedule == null) return NotFound();

            return View(schedule);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,DefenseType,ScheduledAt,Venue,Notes")] DefenseSchedule input)
        {
            if (id != input.Id) return NotFound();

            var schedule = await FindScheduleAsync(id);
            if (schedule == null) return NotFound();

            if (!DefenseSchedule.Types.Contains(input.DefenseType))
                ModelState.AddModelError(nameof(input.DefenseType), "Please select a valid defense type.");

            if (input.ScheduledAt.Year < 2000)
                ModelState.AddModelError(nameof(input.ScheduledAt), "Please enter a valid date and time.");

            if (!ModelState.IsValid)
            {
                input.CapstoneProjectId = schedule.CapstoneProjectId;
                return View(input);
            }

            schedule.DefenseType = input.DefenseType;
            schedule.ScheduledAt = input.ScheduledAt;
            schedule.Venue = input.Venue;
            schedule.Notes = input.Notes;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Defense schedule updated.";
            return RedirectToAction(nameof(Index), new { projectId = schedule.CapstoneProjectId });
        }

        // DELETE (confirmation page, then the real delete) - administrator only
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            var schedule = await FindScheduleAsync(id);
            if (schedule == null) return NotFound();

            return View(schedule);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var schedule = await FindScheduleAsync(id);
            if (schedule == null) return NotFound();

            var projectId = schedule.CapstoneProjectId;

            _context.DefenseSchedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Defense schedule deleted.";
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }
}