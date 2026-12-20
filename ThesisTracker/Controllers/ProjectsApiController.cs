using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [ApiController]
    [Route("api/projects")]
    [Authorize]
    [Produces("application/json")]
    public class ProjectsApiController : ControllerBase
    {
        private readonly ThesisTrackerContext _context;

        public ProjectsApiController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private IQueryable<CapstoneProject> VisibleProjects()
        {
            var query = _context.CapstoneProjects.AsQueryable();

            if (User.IsInRole("Student"))
                query = query.Where(p => p.OwnerId == CurrentUserId
                    || _context.ProjectMembers.Any(m => m.CapstoneProjectId == p.Id && m.StudentId == CurrentUserId));
            else if (User.IsInRole("Faculty"))
                query = query.Where(p => p.AdviserId == CurrentUserId);

            return query;
        }

        private static IQueryable<ProjectDto> ToDto(IQueryable<CapstoneProject> query) =>
            query.Select(p => new ProjectDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,
                Course = p.Course,
                GroupMembers = p.GroupMembers,
                StudentName = p.Owner!.FullName,
                AdviserId = p.AdviserId,
                AdviserName = p.AdviserName,
                DateCreated = p.DateCreated,
                TotalMilestones = p.Tasks.Count,
                CompletedMilestones = p.Tasks.Count(t => t.IsCompleted)
            });

        private async Task<bool> ProjectIsVisibleAsync(int id) =>
            await VisibleProjects().AnyAsync(p => p.Id == id);

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetAll([FromQuery] string? search)
        {
            var query = VisibleProjects();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => p.Title.Contains(s) || p.Course.Contains(s));
            }

            return await ToDto(query.OrderByDescending(p => p.DateCreated)).ToListAsync();
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProjectDto>> GetById(int id)
        {
            var project = await ToDto(VisibleProjects().Where(p => p.Id == id)).FirstOrDefaultAsync();
            if (project == null) return NotFound();

            return project;
        }

        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<ProjectDto>> Create(ProjectInputDto input)
        {
            var adviser = await FindAdviserAsync(input.AdviserId);
            if (adviser == null) return ValidationProblem(ModelState);

            var project = new CapstoneProject
            {
                OwnerId = CurrentUserId,
                Title = input.Title.Trim(),
                Description = input.Description.Trim(),
                Course = input.Course.Trim(),
                GroupMembers = input.GroupMembers?.Trim(),
                AdviserId = adviser.Id,
                AdviserName = adviser.FullName,
                DateCreated = DateTime.Now
            };

            _context.CapstoneProjects.Add(project);
            await _context.SaveChangesAsync();

            var dto = await ToDto(_context.CapstoneProjects.Where(p => p.Id == project.Id)).FirstAsync();
            return CreatedAtAction(nameof(GetById), new { id = project.Id }, dto);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Student,Faculty")]
        public async Task<IActionResult> Update(int id, ProjectInputDto input)
        {
            var project = await VisibleProjects().FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            UserAccount? newAdviser = null;
            if (User.IsInRole("Student") && input.AdviserId != null)
            {
                newAdviser = await FindAdviserAsync(input.AdviserId);
                if (newAdviser == null) return ValidationProblem(ModelState);
            }

            project.Title = input.Title.Trim();
            project.Description = input.Description.Trim();
            project.Course = input.Course.Trim();
            project.GroupMembers = input.GroupMembers?.Trim();

            if (newAdviser != null)
            {
                project.AdviserId = newAdviser.Id;
                project.AdviserName = newAdviser.FullName;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Delete(int id)
        {
            var project = await VisibleProjects().FirstOrDefaultAsync(p => p.Id == id);
            if (project == null) return NotFound();

            _context.CapstoneProjects.Remove(project);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{id:int}/milestones")]
        public async Task<ActionResult<IEnumerable<MilestoneDto>>> GetMilestones(int id)
        {
            if (!await ProjectIsVisibleAsync(id)) return NotFound();

            return await _context.ProjectTasks
                .Where(t => t.CapstoneProjectId == id)
                .OrderBy(t => t.Id)
                .Select(t => new MilestoneDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    IsCompleted = t.IsCompleted,
                    CompletedAt = t.CompletedAt
                })
                .ToListAsync();
        }

        [HttpGet("{id:int}/deadlines")]
        public async Task<ActionResult<IEnumerable<DeadlineDto>>> GetDeadlines(int id)
        {
            if (!await ProjectIsVisibleAsync(id)) return NotFound();

            return await _context.Deadlines
                .Where(d => d.CapstoneProjectId == id)
                .OrderBy(d => d.DueDate)
                .Select(d => new DeadlineDto
                {
                    Id = d.Id,
                    Title = d.Title,
                    DueDate = d.DueDate,
                    Notes = d.Notes
                })
                .ToListAsync();
        }

        [HttpGet("{id:int}/documents")]
        public async Task<ActionResult<IEnumerable<DocumentDto>>> GetDocuments(int id)
        {
            if (!await ProjectIsVisibleAsync(id)) return NotFound();

            return await _context.CapstoneDocuments
                .Where(d => d.CapstoneProjectId == id)
                .OrderByDescending(d => d.UploadedAt)
                .Select(d => new DocumentDto
                {
                    Id = d.Id,
                    Title = d.Title,
                    DocumentType = d.DocumentType,
                    FileName = d.FileName,
                    FileSize = d.FileSize,
                    Status = d.Status,
                    UploadedAt = d.UploadedAt
                })
                .ToListAsync();
        }

        [HttpGet("{id:int}/feedback")]
        public async Task<ActionResult<IEnumerable<FeedbackDto>>> GetFeedback(int id)
        {
            if (!await ProjectIsVisibleAsync(id)) return NotFound();

            return await _context.Feedbacks
                .Where(f => f.CapstoneProjectId == id)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new FeedbackDto
                {
                    Id = f.Id,
                    DocumentId = f.CapstoneDocumentId,
                    FacultyName = f.FacultyName,
                    Comment = f.Comment,
                    CreatedAt = f.CreatedAt
                })
                .ToListAsync();
        }

        private async Task<UserAccount?> FindAdviserAsync(int? adviserId)
        {
            if (adviserId == null)
            {
                ModelState.AddModelError(nameof(ProjectInputDto.AdviserId), "Please provide an adviser id.");
                return null;
            }

            var adviser = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == adviserId && u.Role == "Faculty");

            if (adviser == null)
                ModelState.AddModelError(nameof(ProjectInputDto.AdviserId), "The adviser must be an existing faculty account.");

            return adviser;
        }
    }
}