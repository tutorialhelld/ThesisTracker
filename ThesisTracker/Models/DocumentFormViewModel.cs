using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class DocumentFormViewModel
    {
        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Document Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a document type.")]
        [Display(Name = "Document Type")]
        public string DocumentType { get; set; } = string.Empty;

        [Display(Name = "File (PDF, DOC or DOCX, max 10 MB)")]
        public IFormFile? File { get; set; }

        public string? CurrentFileName { get; set; }
    }
}