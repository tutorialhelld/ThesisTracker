using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Models;

namespace ThesisTracker.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ThesisTrackerContext>();

            try
            {
                if (await context.Users.AnyAsync(u => u.Role == "Administrator"))
                    return;

                var admin = new UserAccount
                {
                    FullName = "System Administrator",
                    Email = "admin@gmail.com",
                    Role = "Administrator",
                    CreatedAt = DateTime.UtcNow
                };
                admin.PasswordHash = new PasswordHasher<UserAccount>().HashPassword(admin, "admin123");

                context.Users.Add(admin);
                await context.SaveChangesAsync();
            }
            catch (Exception)
            {
            }
        }

        public static async Task BackfillProjectMembersAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ThesisTrackerContext>();

            try
            {
                var students = await context.Users
                    .Where(u => u.Role == "Student")
                    .ToListAsync();

                var uniqueByName = students
                    .GroupBy(u => u.FullName.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() == 1)
                    .Select(g => g.First())
                    .ToList();

                var projects = await context.CapstoneProjects
                    .Where(p => p.GroupMembers != null && p.GroupMembers != "")
                    .ToListAsync();

                var existing = (await context.ProjectMembers
                        .Select(m => new { m.CapstoneProjectId, m.StudentId })
                        .ToListAsync())
                    .Select(m => (m.CapstoneProjectId, m.StudentId))
                    .ToHashSet();

                var changed = false;
                foreach (var project in projects)
                {
                    var padded = ", " + string.Join(", ",
                        project.GroupMembers!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        + ", ";

                    foreach (var student in uniqueByName.Where(u => u.Id != project.OwnerId))
                    {
                        var token = ", " + student.FullName.Trim() + ", ";
                        if (!padded.Contains(token, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!existing.Add((project.Id, student.Id))) continue;

                        context.ProjectMembers.Add(new ProjectMember
                        {
                            CapstoneProjectId = project.Id,
                            StudentId = student.Id,
                            AddedAt = DateTime.Now
                        });
                        changed = true;
                    }
                }

                if (changed)
                    await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Project member backfill failed: " + ex.Message);
            }
        }
    }
}