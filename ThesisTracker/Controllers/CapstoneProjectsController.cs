using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize]
    public class CapstoneProjectsController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public CapstoneProjectsController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private async Task<CapstoneProject?> FindProjectAsync(int? id)
        {
            if (id == null) return null;

            var project = await _context.CapstoneProjects
                .Include(p => p.Owner)
                .Include(p => p.Tasks)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return null;
            var allowed = User.IsInRole("Administrator")
                || (User.IsInRole("Faculty") && project.AdviserId == CurrentUserId)
                || project.OwnerId == CurrentUserId
                || await _context.ProjectMembers.AnyAsync(m => m.CapstoneProjectId == project.Id && m.StudentId == CurrentUserId);
            if (!allowed) return null;

            return project;
        }

        private async Task<CapstoneProject?> FindOwnProjectAsync(int? id)
        {
            if (id == null) return null;

            return await _context.CapstoneProjects
                .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == CurrentUserId);
        }

        private async Task LoadAdvisersAsync(int? selectedId = null)
        {
            var advisers = await _context.Users
                .Where(u => u.Role == "Faculty")
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewData["Advisers"] = new SelectList(advisers, "Id", "FullName", selectedId);
        }
        private async Task LoadStudentsAsync(int? excludeUserId = null, IEnumerable<string>? selectedNames = null)
        {
            var selectedSet = (selectedNames ?? Enumerable.Empty<string>())
                .Select(s => s.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var students = await _context.Users
                .Where(u => u.Role == "Student" && (!excludeUserId.HasValue || u.Id != excludeUserId.Value))
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewData["Students"] = students.Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = u.FullName,
                Selected = selectedSet.Contains(u.FullName)
            }).ToList();
        }

        private async Task<List<UserAccount>> ResolveMembersAsync(IEnumerable<string> names, int ownerId)
        {
            var students = await _context.Users
                .Where(u => u.Role == "Student" && u.Id != ownerId)
                .ToListAsync();

            var found = new List<UserAccount>();
            foreach (var name in names)
            {
                var matches = students
                    .Where(u => string.Equals(u.FullName.Trim(), name, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (matches.Count > 1)
                    ModelState.AddModelError(nameof(CapstoneProject.GroupMembers),
                        "More than one student is named \"" + name + "\". Please ask the admin to make the names different.");
                else if (matches.Count == 1)
                    found.Add(matches[0]);
                else
                    ModelState.AddModelError(nameof(CapstoneProject.GroupMembers),
                        "Could not find a student account named \"" + name + "\". Please pick the member from the list again.");
            }

            return found;
        }

        private async Task SyncMembersAsync(CapstoneProject project, List<UserAccount> students)
        {
            var current = project.Id == 0
                ? new List<ProjectMember>()
                : await _context.ProjectMembers.Where(m => m.CapstoneProjectId == project.Id).ToListAsync();

            var keep = students.Select(u => u.Id).ToHashSet();

            _context.ProjectMembers.RemoveRange(current.Where(m => !keep.Contains(m.StudentId)));

            var already = current.Select(m => m.StudentId).ToHashSet();
            foreach (var student in students.Where(u => !already.Contains(u.Id)))
            {
                _context.ProjectMembers.Add(new ProjectMember
                {
                    CapstoneProject = project,
                    StudentId = student.Id,
                    AddedAt = DateTime.Now
                });
            }
        }

        private async Task<UserAccount?> FindAdviserAsync(int? adviserId)
        {
            if (adviserId == null)
            {
                ModelState.AddModelError(nameof(CapstoneProject.AdviserId), "Please select your adviser.");
                return null;
            }

            var adviser = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == adviserId && u.Role == "Faculty");

            if (adviser == null)
                ModelState.AddModelError(nameof(CapstoneProject.AdviserId), "Please select a valid adviser.");

            return adviser;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var projects = _context.CapstoneProjects
                .Include(p => p.Owner)
                .Include(p => p.Tasks)
                .AsQueryable();

            if (User.IsInRole("Student"))
                projects = projects.Where(p => p.OwnerId == CurrentUserId
                    || _context.ProjectMembers.Any(m => m.CapstoneProjectId == p.Id && m.StudentId == CurrentUserId));
            else if (User.IsInRole("Faculty"))
                projects = projects.Where(p => p.AdviserId == CurrentUserId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                projects = projects.Where(p => p.Title.Contains(s)
                    || p.Course.Contains(s)
                    || (p.GroupMembers != null && p.GroupMembers.Contains(s))
                    || (p.AdviserName != null && p.AdviserName.Contains(s))
                    || (p.Owner != null && p.Owner.FullName.Contains(s)));
            }

            ViewData["CurrentSearch"] = search;
            return View(await projects.OrderByDescending(p => p.DateCreated).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            var project = await FindProjectAsync(id);
            if (project == null) return NotFound();

            return View(project);
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create()
        {
            await LoadAdvisersAsync();
            await LoadStudentsAsync();
            return View(new CapstoneProject());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(
           [Bind("Title,Description,Course,GroupMembers,AdviserId")] CapstoneProject project)
        {
            var currentUser = await _context.Users.FindAsync(CurrentUserId);
            var member1Name = currentUser?.FullName ?? User.Identity?.Name ?? "You";

            var otherMembers = (project.GroupMembers ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(m => !string.Equals(m, "N/A", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(m, member1Name, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (otherMembers.Count < 1 || otherMembers.Count > 3)
            {
                ModelState.AddModelError(
                    nameof(CapstoneProject.GroupMembers),
                    "Please select 1 to 3 additional group members.");
            }

            var adviser = await FindAdviserAsync(project.AdviserId);
            var memberAccounts = await ResolveMembersAsync(otherMembers, CurrentUserId);

            if (!ModelState.IsValid)
            {
                ViewData["Member1Name"] = member1Name;
                project.GroupMembers = string.Join(", ", otherMembers);
                await LoadAdvisersAsync(project.AdviserId);
                await LoadStudentsAsync(excludeUserId: CurrentUserId, selectedNames: otherMembers);
                return View(project);
            }

            var allMembers = new List<string> { member1Name };
            allMembers.AddRange(otherMembers);

            project.GroupMembers = string.Join(", ", allMembers);
            project.AdviserName = adviser!.FullName;
            project.OwnerId = CurrentUserId;
            project.DateCreated = DateTime.Now;

            _context.Add(project);
            await SyncMembersAsync(project, memberAccounts);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Capstone project created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Student,Faculty")]
        public async Task<IActionResult> Edit(int? id)
        {
            var project = await _context.CapstoneProjects
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            var canEdit = (User.IsInRole("Faculty") && project.AdviserId == CurrentUserId)
                || project.OwnerId == CurrentUserId;
            if (!canEdit) return NotFound();

            var member1Name = project.Owner?.FullName ?? "Owner";
            ViewData["Member1Name"] = member1Name;

            var otherMembers = (project.GroupMembers ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(m => !string.Equals(m, "N/A", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(m, member1Name, StringComparison.OrdinalIgnoreCase))
                .ToList();

            project.GroupMembers = string.Join(", ", otherMembers);

            await LoadAdvisersAsync(project.AdviserId);
            await LoadStudentsAsync(excludeUserId: project.OwnerId, selectedNames: otherMembers);
            return View(project);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student,Faculty")]
        public async Task<IActionResult> Edit(
     int id,
     [Bind("Id,Title,Description,Course,GroupMembers,AdviserId")] CapstoneProject input)
        {
            if (id != input.Id) return NotFound();

            var project = await _context.CapstoneProjects
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            var allowed = User.IsInRole("Administrator")
                || (User.IsInRole("Faculty") && project.AdviserId == CurrentUserId)
                || project.OwnerId == CurrentUserId;
            if (!allowed) return NotFound();

            var member1Name = project.Owner?.FullName ?? "Owner";

            var otherMembers = (input.GroupMembers ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(m => !string.Equals(m, "N/A", StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(m, member1Name, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (otherMembers.Count < 1 || otherMembers.Count > 3)
            {
                ModelState.AddModelError(
                    nameof(CapstoneProject.GroupMembers),
                    "Please select 1 to 3 additional group members.");
            }

            UserAccount? newAdviser = null;
            if (User.IsInRole("Student"))
                newAdviser = await FindAdviserAsync(input.AdviserId);

            var memberAccounts = await ResolveMembersAsync(otherMembers, project.OwnerId);

            if (!ModelState.IsValid)
            {
                ViewData["Member1Name"] = member1Name;
                input.GroupMembers = string.Join(", ", otherMembers);
                input.AdviserId = project.AdviserId;
                input.AdviserName = project.AdviserName;
                await LoadAdvisersAsync(User.IsInRole("Student") ? input.AdviserId : project.AdviserId);
                await LoadStudentsAsync(excludeUserId: project.OwnerId, selectedNames: otherMembers);
                return View(input);
            }

            var allMembers = new List<string> { member1Name };
            allMembers.AddRange(otherMembers);

            project.Title = input.Title;
            project.Description = input.Description;
            project.Course = input.Course;
            project.GroupMembers = string.Join(", ", allMembers);
            await SyncMembersAsync(project, memberAccounts);

            if (newAdviser != null)
            {
                project.AdviserId = newAdviser.Id;
                project.AdviserName = newAdviser.FullName;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Capstone project updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Delete(int? id)
        {
            var project = await FindOwnProjectAsync(id);
            if (project == null) return NotFound();

            return View(project);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var project = await FindOwnProjectAsync(id);
            if (project == null) return NotFound();

            _context.CapstoneProjects.Remove(project);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Capstone project deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}