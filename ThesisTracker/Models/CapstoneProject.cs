using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThesisTracker.Models
{
    public class CapstoneProject
    {
        public int Id { get; set; }

        public int OwnerId { get; set; }
        public UserAccount? Owner { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Project Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(1000, MinimumLength = 20, ErrorMessage = "Description must be 20 to 1000 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Course / Program")]
        public string Course { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Group Members")]
        public string? GroupMembers { get; set; }

        [Display(Name = "Adviser")]
        public int? AdviserId { get; set; }
        public UserAccount? Adviser { get; set; }

        [StringLength(80)]
        [Display(Name = "Adviser")]
        public string? AdviserName { get; set; }

        [Display(Name = "Date Created")]
        public DateTime DateCreated { get; set; }

        public List<ProjectTask> Tasks { get; set; } = new();

        [NotMapped]
        public int ProgressPercent =>
            Tasks.Count == 0 ? 0 : (int)Math.Round(Tasks.Count(t => t.IsCompleted) * 100.0 / Tasks.Count);
    }
}