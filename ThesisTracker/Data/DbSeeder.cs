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
    }
}