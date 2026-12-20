using Microsoft.EntityFrameworkCore;
using ThesisTracker.Models;

namespace ThesisTracker.Data
{
    public class ThesisTrackerContext : DbContext
    {
        public ThesisTrackerContext(DbContextOptions<ThesisTrackerContext> options) : base(options)
        {
        }

        public DbSet<UserAccount> Users { get; set; }
        public DbSet<CapstoneProject> CapstoneProjects { get; set; }
        public DbSet<CapstoneDocument> CapstoneDocuments { get; set; }
        public DbSet<Deadline> Deadlines { get; set; }
        public DbSet<ProjectTask> ProjectTasks { get; set; }
        public DbSet<Panelist> Panelists { get; set; }
        public DbSet<DefenseSchedule> DefenseSchedules { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<CapstoneProject>()
                .HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CapstoneProject>()
                .HasOne(p => p.Adviser)
                .WithMany()
                .HasForeignKey(p => p.AdviserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CapstoneDocument>()
                .HasOne(d => d.CapstoneProject)
                .WithMany()
                .HasForeignKey(d => d.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Deadline>()
                .HasOne(d => d.CapstoneProject)
                .WithMany()
                .HasForeignKey(d => d.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Panelist>()
                .HasOne(p => p.CapstoneProject)
                .WithMany()
                .HasForeignKey(p => p.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DefenseSchedule>()
                .HasOne(d => d.CapstoneProject)
                .WithMany()
                .HasForeignKey(d => d.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CapstoneDocument>()
                .Property(d => d.Status)
                .HasDefaultValue("Pending");

            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.CapstoneProject)
                .WithMany()
                .HasForeignKey(f => f.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProjectMember>()
                .HasOne(m => m.CapstoneProject)
                .WithMany()
                .HasForeignKey(m => m.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ProjectMember>()
                .HasOne(m => m.Student)
                .WithMany()
                .HasForeignKey(m => m.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProjectMember>()
                .HasIndex(m => new { m.CapstoneProjectId, m.StudentId })
                .IsUnique();

            modelBuilder.Entity<ProjectTask>()
                .HasOne(t => t.CapstoneProject)
                .WithMany(p => p.Tasks)
                .HasForeignKey(t => t.CapstoneProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}