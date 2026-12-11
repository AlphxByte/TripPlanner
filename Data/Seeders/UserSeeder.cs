using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Data.Seeders
{
    public static class UserSeeder
    {
        public static async Task Initialize(
            IServiceProvider serviceProvider,
            IConfiguration configuration
        )
        {
            using (var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
            {
                // Add roles
                if (!context.Roles.Any())
                {
                    context.Roles.AddRange(
                        new IdentityRole
                        {
                            Id = "0926214c-c587-414b-8a02-7020679f1b50",
                            Name = "Admin",
                            NormalizedName = "ADMIN"
                        },
                        new IdentityRole
                        {
                            Id = "0926214c-c587-414b-8a02-7020679f1b51",
                            Name = "Organizer",
                            NormalizedName = "ORGANIZER"
                        },
                        new IdentityRole
                        {
                            Id = "0926214c-c587-414b-8a02-7020679f1b52",
                            Name = "User",
                            NormalizedName = "USER"
                        }
                    );
                }

                var userManager = serviceProvider.GetRequiredService<UserManager<User>>();
                string adminEmail = "admin@gmail.com";

                // Add admin account if it doesn't exists
                if (await userManager.FindByEmailAsync(adminEmail) == null)
                {
                    context.Users.AddRange(
                        new User
                        {
                            Id = "f327f111-26e9-4aa5-ac88-c4de8529b525",
                            UserName = "admin",
                            DisplayName = "admin",
                            IsBlocked = false,
                            NormalizedUserName = "ADMIN",
                            Email = adminEmail,
                            NormalizedEmail = adminEmail.ToUpper(),
                            EmailConfirmed = true,
                            PasswordHash = "AQAAAAIAAYagAAAAEOxFSHbKIfCRfrUaabZoPQcWSGXINLfDa9fQNWKBlPxncoh22a6BTrRrUpArxHxNCA=="
                        }
                    );

                    context.UserRoles.AddRange(
                        new IdentityUserRole<string>
                        {
                            RoleId = "0926214c-c587-414b-8a02-7020679f1b50",
                            UserId = "f327f111-26e9-4aa5-ac88-c4de8529b525"
                        }
                    );
                }

                context.SaveChanges();
            }
        }
    }
}
