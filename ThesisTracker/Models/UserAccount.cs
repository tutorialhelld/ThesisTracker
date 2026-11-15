using System.ComponentModel.DataAnnotations;

namespace ThesisTracker.Models
{
    public class UserAccount
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Full Name")]
        [StringLength(80)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        // Never store the plain password. This holds the hashed version.
        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        // "Student" or "Faculty"
        [Required]
        public string Role { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
