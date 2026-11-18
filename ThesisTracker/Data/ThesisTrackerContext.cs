using Microsoft.EntityFrameworkCore;
using ThesisTracker.Models;

namespace ThesisTracker.Data
{
    public class ThesisTrackerContext : DbContext
    {
        public ThesisTrackerContext(DbContextOptions<ThesisTrackerContext> options)
            : base(options)
        {
        }

        public DbSet<UserAccount> Users => Set<UserAccount>();
        public DbSet<CapstoneProject> CapstoneProjects => Set<CapstoneProject>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserAccount>()
                .HasIndex(u => u.Email)
                .IsUnique();


        }
    }
}
