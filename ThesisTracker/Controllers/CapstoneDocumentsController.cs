using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Data;
using ThesisTracker.Models;

namespace ThesisTracker.Controllers
{
    // Students: submit, edit and delete documents of their OWN projects.
    // Faculty instructors: view and download documents of every project (review only).
    [Authorize]
    public class CapstoneDocumentsController : Controller
    {
        private static readonly string[] AllowedExtensions = { ".pdf", ".doc", ".docx" };
        private const long MaxFileSize = 10 * 1024 * 1024; // 10 MB

        private readonly ThesisTrackerContext _context;

        public CapstoneDocumentsController(ThesisTrackerContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private async Task<CapstoneProject?> FindProjectAsync(int? projectId)
        {
            if (projectId == null) return null;

            var project = await _context.CapstoneProjects
                .FirstOrDefaultAsync(p => p.Id == projectId);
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

        private static IQueryable<CapstoneDocument> WithoutFileBytes(IQueryable<CapstoneDocument> query) =>
            query.Select(d => new CapstoneDocument
            {
                Id = d.Id,
                CapstoneProjectId = d.CapstoneProjectId,
                Title = d.Title,
                DocumentType = d.DocumentType,
                FileName = d.FileName,
                ContentType = d.ContentType,
                FileSize = d.FileSize,
                Status = d.Status,
                UploadedAt = d.UploadedAt
            });

        private async Task<CapstoneDocument?> FindDocumentInfoAsync(int? id, bool ownOnly)
        {
            if (id == null) return null;

            var doc = await WithoutFileBytes(
                    _context.CapstoneDocuments.Where(d => d.Id == id))
                .FirstOrDefaultAsync();
            if (doc == null) return null;

            var project = ownOnly
                ? await FindOwnProjectAsync(doc.CapstoneProjectId)
                : await FindProjectAsync(doc.CapstoneProjectId);

            return project == null ? null : doc;
        }

        private void ValidateFile(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(extension))
                ModelState.AddModelError("File", "Only PDF, DOC or DOCX files are allowed.");

            if (file.Length > MaxFileSize)
                ModelState.AddModelError("File", "The file must be 10 MB or smaller.");
        }

        public async Task<IActionResult> Index(int? projectId)
        {
            var project = await FindProjectAsync(projectId);
            if (project == null) return NotFound();

            ViewData["Project"] = project;

            var documents = await WithoutFileBytes(
                    _context.CapstoneDocuments
                        .Where(d => d.CapstoneProjectId == project.Id)
                        .OrderByDescending(d => d.UploadedAt))
                .ToListAsync();

            return View(documents);
        }
        public async Task<IActionResult> Details(int? id)
        {
            var doc = await FindDocumentInfoAsync(id, ownOnly: false);
            if (doc == null) return NotFound();

            ViewData["IsOwner"] = await _context.CapstoneProjects
                .AnyAsync(p => p.Id == doc.CapstoneProjectId && p.OwnerId == CurrentUserId);

            return View(doc);
        }

        public async Task<IActionResult> Download(int? id)
        {
            var info = await FindDocumentInfoAsync(id, ownOnly: false);
            if (info == null) return NotFound();

            var file = await _context.CapstoneDocuments.FindAsync(info.Id);
            if (file == null) return NotFound();

            return File(file.FileContent, file.ContentType, file.FileName);
        }

        private async Task<string?> GetClosedMessageAsync(int projectId)
        {
            var dueDates = await _context.Deadlines
                .Where(d => d.CapstoneProjectId == projectId)
                .Select(d => d.DueDate)
                .ToListAsync();

            if (dueDates.Count > 0 && dueDates.All(d => d.Date < DateTime.Today))
                return "Submission is closed. The deadline was " + dueDates.Max().ToString("MMM dd, yyyy")
                    + ". Please contact your adviser.";

            return null;
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(int? projectId)
        {
            var project = await FindOwnProjectAsync(projectId);
            if (project == null) return NotFound();

            var closed = await GetClosedMessageAsync(project.Id);
            if (closed != null)
                ModelState.AddModelError(string.Empty, closed);

            return View(new DocumentFormViewModel { CapstoneProjectId = project.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Create(DocumentFormViewModel model)
        {
            var project = await FindOwnProjectAsync(model.CapstoneProjectId);
            if (project == null) return NotFound();

            var closed = await GetClosedMessageAsync(project.Id);
            if (closed != null)
                ModelState.AddModelError(string.Empty, closed);

            if (!CapstoneDocument.DocumentTypes.Contains(model.DocumentType))
                ModelState.AddModelError(nameof(model.DocumentType), "Please select a valid document type.");

            if (model.File == null || model.File.Length == 0)
                ModelState.AddModelError("File", "Please choose a file to upload.");
            else
                ValidateFile(model.File);

            if (!ModelState.IsValid)
                return View(model);

            using var stream = new MemoryStream();
            await model.File!.CopyToAsync(stream);

            var document = new CapstoneDocument
            {
                CapstoneProjectId = project.Id,
                Title = model.Title.Trim(),
                DocumentType = model.DocumentType,
                FileName = Path.GetFileName(model.File.FileName),
                ContentType = string.IsNullOrWhiteSpace(model.File.ContentType)
                    ? "application/octet-stream"
                    : model.File.ContentType,
                FileSize = model.File.Length,
                FileContent = stream.ToArray(),
                UploadedAt = DateTime.Now
            };

            _context.Add(document);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Document submitted.";
            return RedirectToAction(nameof(Index), new { projectId = project.Id });
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(int? id)
        {
            var doc = await FindDocumentInfoAsync(id, ownOnly: true);
            if (doc == null) return NotFound();

            return View(new DocumentFormViewModel
            {
                Id = doc.Id,
                CapstoneProjectId = doc.CapstoneProjectId,
                Title = doc.Title,
                DocumentType = doc.DocumentType,
                CurrentFileName = doc.FileName
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Edit(int id, DocumentFormViewModel model)
        {
            if (id != model.Id) return NotFound();

            var info = await FindDocumentInfoAsync(id, ownOnly: true);
            if (info == null) return NotFound();

            model.CapstoneProjectId = info.CapstoneProjectId;
            model.CurrentFileName = info.FileName;

            if (!CapstoneDocument.DocumentTypes.Contains(model.DocumentType))
                ModelState.AddModelError(nameof(model.DocumentType), "Please select a valid document type.");

            var replacingFile = model.File != null && model.File.Length > 0;
            if (replacingFile)
                ValidateFile(model.File!);

            if (!ModelState.IsValid)
                return View(model);

            var document = await _context.CapstoneDocuments.FindAsync(id);
            if (document == null) return NotFound();

            document.Title = model.Title.Trim();
            document.DocumentType = model.DocumentType;

            if (replacingFile)
            {
                using var stream = new MemoryStream();
                await model.File!.CopyToAsync(stream);

                document.FileName = Path.GetFileName(model.File.FileName);
                document.ContentType = string.IsNullOrWhiteSpace(model.File.ContentType)
                    ? "application/octet-stream"
                    : model.File.ContentType;
                document.FileSize = model.File.Length;
                document.FileContent = stream.ToArray();
                document.UploadedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Document updated.";
            return RedirectToAction(nameof(Index), new { projectId = document.CapstoneProjectId });
        }

        [HttpGet]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Delete(int? id)
        {
            var doc = await FindDocumentInfoAsync(id, ownOnly: true);
            if (doc == null) return NotFound();

            return View(doc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var info = await FindDocumentInfoAsync(id, ownOnly: true);
            if (info == null) return NotFound();

            var document = await _context.CapstoneDocuments.FindAsync(id);
            if (document == null) return NotFound();

            var projectId = document.CapstoneProjectId;

            _context.CapstoneDocuments.Remove(document);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Document deleted.";
            return RedirectToAction(nameof(Index), new { projectId });
        }
    }
}