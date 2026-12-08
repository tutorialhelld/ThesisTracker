using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThesisTracker.Models;

namespace ThesisTracker.Data
{
    // Creates the first administrator account, because nobody can register as Administrator.
    // Default login:  admin@thesistracker.com  /  Admin@123   (change the password after logging in)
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
                    Email = "admin@thesistracker.com",
                    Role = "Administrator",
                    CreatedAt = DateTime.UtcNow
                };
                admin.PasswordHash = new PasswordHasher<UserAccount>().HashPassword(admin, "Admin@123");

                context.Users.Add(admin);
                await context.SaveChangesAsync();
            }
            catch (Exception)
            {
                // The database is not ready yet (run Update-Database first). Nothing to seed.
            }
        }
    }
}