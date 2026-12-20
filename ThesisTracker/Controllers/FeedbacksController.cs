using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    [Authorize]
    public class FeedbacksController : Controller
    {
        private readonly ThesisTrackerContext _context;

        public FeedbacksController(ThesisTrackerContext context)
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

            return allowed ? project : null;
        }

        private bool IsAdviserOf(CapstoneProject project) =>
            User.IsInRole("Faculty") && project.AdviserId == CurrentUserId;

        private async Task<string?> FindDocumentTitleAsync(int projectId, int? documentId)
        {
            if (documentId == null) return null;

            return await _context.CapstoneDocuments
                .Where(d => d.Id == documentId && d.CapstoneProjectId == projectId)
                .Select(d => d.Title)
                .FirstOrDefaultAsync();
        }

        public async Task<IActionResult> Index(int? projectId, int? documentId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            string? documentTitle = null;
            if (documentId != null)
            {
                documentTitle = await FindDocumentTitleAsync(project.Id, documentId);
                if (documentTitle == null) return NotFound();
            }

            var items = await _context.Feedbacks
                .Where(f => f.CapstoneProjectId == project.Id && f.CapstoneDocumentId == documentId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            ViewData["Project"] = project;
            ViewData["DocumentId"] = documentId;
            ViewData["DocumentTitle"] = documentTitle;
            if (documentId != null)
            {
                ViewData["DocumentStatus"] = await _context.CapstoneDocuments
                    .Where(d => d.Id == documentId)
                    .Select(d => d.Status)
                    .FirstOrDefaultAsync();
            }
            ViewData["CanWrite"] = IsAdviserOf(project);
            ViewData["CurrentUserId"] = CurrentUserId;

            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> Create(int projectId, int? documentId, string? comment)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null || !IsAdviserOf(project)) return NotFound();

            if (documentId != null && await FindDocumentTitleAsync(project.Id, documentId) == null)
                return NotFound();

            comment = comment?.Trim() ?? "";
            if (comment.Length < 5 || comment.Length > 1000)
            {
                TempData["Error"] = "Feedback must be 5 to 1000 characters.";
                return RedirectToAction(nameof(Index), new { projectId, documentId });
            }

            var faculty = await _context.Users.FindAsync(CurrentUserId);

            _context.Feedbacks.Add(new Feedback
            {
                CapstoneProjectId = project.Id,
                CapstoneDocumentId = documentId,
                FacultyId = CurrentUserId,
                FacultyName = faculty?.FullName ?? "Adviser",
                Comment = comment,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Feedback posted.";
            return RedirectToAction(nameof(Index), new { projectId, documentId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> SetStatus(int projectId, int documentId, string status)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null || !IsAdviserOf(project)) return NotFound();

            if (!CapstoneDocument.Statuses.Contains(status)) return BadRequest();
            var doc = await _context.CapstoneDocuments
                .Where(d => d.Id == documentId && d.CapstoneProjectId == project.Id)
                .Select(d => new CapstoneDocument { Id = d.Id, CapstoneProjectId = d.CapstoneProjectId })
                .FirstOrDefaultAsync();
            if (doc == null) return NotFound();

            _context.Attach(doc);
            doc.Status = status;
            _context.Entry(doc).Property(d => d.Status).IsModified = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Document status set to " + status + ".";
            return RedirectToAction(nameof(Index), new { projectId, documentId });
        }

        private async Task<Feedback?> FindOwnFeedbackAsync(int? id)
        {
            if (id == null) return null;

            var feedback = await _context.Feedbacks.FindAsync(id);
            if (feedback == null || feedback.FacultyId != CurrentUserId) return null;

            var project = await FindProjectAsync(feedback.CapstoneProjectId);
            if (project == null || !IsAdviserOf(project)) return null;

            return feedback;
        }

        [HttpGet]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> Edit(int? id)
        {
            var feedback = await FindOwnFeedbackAsync(id);
            if (feedback == null) return NotFound();

            return View(feedback);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Comment")] Feedback input)
        {
            if (id != input.Id) return NotFound();

            var feedback = await FindOwnFeedbackAsync(id);
            if (feedback == null) return NotFound();

            ModelState.Remove(nameof(Feedback.FacultyName));

            if (!ModelState.IsValid)
            {
                input.CapstoneProjectId = feedback.CapstoneProjectId;
                input.CapstoneDocumentId = feedback.CapstoneDocumentId;
                return View(input);
            }

            feedback.Comment = input.Comment.Trim();
            feedback.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Feedback updated.";
            return RedirectToAction(nameof(Index),
                new { projectId = feedback.CapstoneProjectId, documentId = feedback.CapstoneDocumentId });
        }

        [HttpGet]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> Delete(int? id)
        {
            var feedback = await FindOwnFeedbackAsync(id);
            if (feedback == null) return NotFound();

            return View(feedback);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Faculty")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var feedback = await FindOwnFeedbackAsync(id);
            if (feedback == null) return NotFound();

            var projectId = feedback.CapstoneProjectId;
            var documentId = feedback.CapstoneDocumentId;

            _context.Feedbacks.Remove(feedback);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Feedback deleted.";
            return RedirectToAction(nameof(Index), new { projectId, documentId });
        }
    }
}