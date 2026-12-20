namespace ThesisTracker.Models
{
    public class ProjectMember
    {
        public int Id { get; set; }

        public int CapstoneProjectId { get; set; }
        public CapstoneProject? CapstoneProject { get; set; }

        public int StudentId { get; set; }
        public UserAccount? Student { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.Now;
    }
}