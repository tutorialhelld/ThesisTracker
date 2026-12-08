using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{

    public class Panelist
    {
        public static readonly string[] Roles =
        {
            "Panel Chairperson",
            "Panel Member"
        };

        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        [Required]
        [StringLength(80)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        public string Role { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }
    }
}