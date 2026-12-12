using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class ProjectDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public string? GroupMembers { get; set; }
        public string? StudentName { get; set; }
        public int? AdviserId { get; set; }
        public string? AdviserName { get; set; }
        public DateTime DateCreated { get; set; }
        public int TotalMilestones { get; set; }
        public int CompletedMilestones { get; set; }
        public int ProgressPercent =>
            TotalMilestones == 0 ? 0 : (int)Math.Round(CompletedMilestones * 100.0 / TotalMilestones);
    }

    public class ProjectInputDto
    {
        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000, MinimumLength = 20, ErrorMessage = "Description must be 20 to 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Course { get; set; } = string.Empty;

        [StringLength(200)]
        public string? GroupMembers { get; set; }

        public int? AdviserId { get; set; }
    }

    public class MilestoneDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class DocumentDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }

    public class FeedbackDto
    {
        public int Id { get; set; }
        public int? DocumentId { get; set; }
        public string FacultyName { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class DeadlineDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string? Notes { get; set; }
    }
}