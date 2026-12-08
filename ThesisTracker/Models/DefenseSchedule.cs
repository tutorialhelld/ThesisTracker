using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThesisTracker.Models
{
    // A defense schedule set by the administrator. Students and faculty can view it.
    public class DefenseSchedule
    {
        public static readonly string[] Types =
        {
            "Proposal Defense",
            "Final Defense",
            "Re-defense"
        };

        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        [Required]
        [StringLength(40)]
        [Display(Name = "Defense Type")]
        public string DefenseType { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date and Time")]
        public DateTime ScheduledAt { get; set; }

        [Required]
        [StringLength(100)]
        public string Venue { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Notes { get; set; }

        // Display helper (not stored in the database)
        [NotMapped]
        public string StatusText
        {
            get
            {
                var days = (ScheduledAt.Date - DateTime.Today).Days;
                return days < 0 ? "Done" : days == 0 ? "Today" : $"In {days} day(s)";
            }
        }

        [NotMapped]
        public string StatusClass
        {
            get
            {
                var days = (ScheduledAt.Date - DateTime.Today).Days;
                return days < 0 ? "bg-secondary" : days <= 7 ? "bg-warning text-dark" : "bg-success";
            }
        }
    }
}