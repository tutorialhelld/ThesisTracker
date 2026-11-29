using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class CapstoneDocument
    {
        public static readonly string[] DocumentTypes =
        {
            "Project Proposal",
            "Chapter 1",
            "Chapter 2",
            "Chapter 3",
            "Chapter 4",
            "Chapter 5",
            "Full Manuscript",
            "Revision",
            "Other"
        };

        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Document Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        [Display(Name = "Document Type")]
        public string DocumentType { get; set; } = string.Empty;

        [StringLength(255)]
        [Display(Name = "File Name")]
        public string FileName { get; set; } = string.Empty;

        [StringLength(150)]
        public string ContentType { get; set; } = "application/octet-stream";

        [Display(Name = "File Size")]
        public long FileSize { get; set; }

        public byte[] FileContent { get; set; } = Array.Empty<byte>();

        [Display(Name = "Uploaded")]
        public DateTime UploadedAt { get; set; }
    }
}