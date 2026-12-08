using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ThesisTracker.Models
{
    public class Deadline
    {
        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        [Required]
        [StringLength(120)]
        [Display(Name = "Deadline For")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        [StringLength(300)]
        public string? Notes { get; set; }

        [NotMapped]
        public int DaysLeft => (DueDate.Date - DateTime.Today).Days;

        [NotMapped]
        public string StatusText =>
            DaysLeft < 0 ? "Overdue" : DaysLeft == 0 ? "Due today" : $"{DaysLeft} day(s) left";

        [NotMapped]
        public string StatusClass =>
            DaysLeft < 0 ? "bg-danger" : DaysLeft <= 7 ? "bg-warning text-dark" : "bg-success";
    }
}