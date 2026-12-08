using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class ProjectTask
    {
        public static readonly string[] SuggestedTasks =
        {
            "Project proposal approved",
            "Chapter 1 - Introduction",
            "Chapter 2 - Review of Related Literature",
            "Chapter 3 - Methodology",
            "Proposal defense",
            "System / project development",
            "Testing and revisions",
            "Chapter 4 and 5 - Results and conclusions",
            "Final defense",
            "Final manuscript submitted"
        };

        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Task")]
        public string Title { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [Display(Name = "Completed")]
        public bool IsCompleted { get; set; }

        [Display(Name = "Date Completed")]
        public DateTime? CompletedAt { get; set; }
    }
}