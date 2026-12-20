using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Data.Seeders
{
    public class UserSeeder
    {
        const int USER_ACCOUNTS_COUNT = 100;
        const int BLOCKED_USER_ACCOUNTS_COUNT = 10;

        public static async Task SeedData(
            IServiceProvider serviceProvider,
            IConfiguration configuration
        )
        {
            using (var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
            {
                ILogger<UserSeeder> logger = serviceProvider.GetRequiredService<ILogger<UserSeeder>>();

                // Add roles
                if (!context.Roles.Any())
                {
                    context.Roles.AddRange(
                        new IdentityRole
                        {
                            Id = Guid.NewGuid().ToString(),
                            Name = "Admin",
                            NormalizedName = "ADMIN"
                        },
                        new IdentityRole
                        {
                            Id = Guid.NewGuid().ToString(),
                            Name = "User",
                            NormalizedName = "USER"
                        }
                    );

                    context.SaveChanges();
                    logger.LogInformation("User roles seeded!");
                }

                if (!context.Users.Any())
                {
                    var userManager = serviceProvider.GetRequiredService<UserManager<User>>();
                    var passwordHasher = new PasswordHasher<User>();

                    // Get admin credentials
                    string adminId = Guid.NewGuid().ToString();
                    string? adminEmail = configuration["Accounts:Admin:Email"];
                    string? adminPassword = configuration["Accounts:Admin:Password"];
                    if (adminEmail == null || adminPassword == null)
                    {
                        throw new Exception("Admin email or password not found.");
                    }

                    // Add admin account
                    context.Users.AddRange(
                        new User
                        {
                            Id = adminId,
                            UserName = "admin",
                            DisplayName = "admin",
                            IsBlocked = false,
                            NormalizedUserName = "ADMIN",
                            Email = adminEmail,
                            NormalizedEmail = adminEmail.ToUpper(),
                            EmailConfirmed = true,
                            PasswordHash = passwordHasher.HashPassword(null!, adminPassword)
                        }
                    );

                    // Get admin role
                    IdentityRole? adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
                    if (adminRole == null)
                    {
                        throw new Exception("Admin role not found.");
                    }

                    context.UserRoles.AddRange(
                        new IdentityUserRole<string>
                        {
                            RoleId = adminRole.Id,
                            UserId = adminId
                        }
                    );

                    logger.LogInformation("Admin account seeded!");

                    // Get user role
                    IdentityRole? userRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "User");
                    if (userRole == null)
                    {
                        throw new Exception("User role not found.");
                    }

                    // Get user password
                    string? userPassword = configuration["Accounts:UserAccounts:Password"];
                    if (userPassword == null)
                    {
                        throw new Exception("User password not found.");
                    }

                    Random random = new Random();
                    bool[] isBlocked = new bool[USER_ACCOUNTS_COUNT + 1];
                    for (int i = 1; i <= USER_ACCOUNTS_COUNT; ++i)
                    {
                        isBlocked[i] = false;
                    }

                    for (int i = 1; i <= BLOCKED_USER_ACCOUNTS_COUNT; ++i)
                    {
                        int blockedUser;
                        do
                        {
                            blockedUser = random.Next(1, USER_ACCOUNTS_COUNT + 1);
                        } while (isBlocked[blockedUser]);

                        isBlocked[blockedUser] = true;
                    }

                    // Add sample user accounts
                    for (int i = 1; i <= USER_ACCOUNTS_COUNT; ++i)
                    {
                        string userId = Guid.NewGuid().ToString();
                        string userEmail = "test" + i + "@gmail.com";
                        string userName = "test" + i;

                        context.Users.AddRange(
                            new User
                            {
                                Id = userId,
                                UserName = userName,
                                DisplayName = "test",
                                IsBlocked = isBlocked[i],
                                NormalizedUserName = userName.ToUpper(),
                                Email = userEmail,
                                NormalizedEmail = userEmail.ToUpper(),
                                EmailConfirmed = true,
                                PasswordHash = passwordHasher.HashPassword(null!, userPassword)
                            }
                        );

                        context.UserRoles.AddRange(
                            new IdentityUserRole<string>
                            {
                                RoleId = userRole.Id,
                                UserId = userId
                            }
                        );
                    }

                    context.SaveChanges();
                    logger.LogInformation("User accounts seeded!");
                }
            }
        }
    }
}
