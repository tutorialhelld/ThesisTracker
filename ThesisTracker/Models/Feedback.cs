using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        public int? CapstoneDocumentId { get; set; }

        public int FacultyId { get; set; }

        [StringLength(100)]
        public string FacultyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please write your feedback.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Feedback must be 5 to 1000 characters.")]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}