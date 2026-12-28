using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using TripPlanner.Data;
using TripPlanner.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TripPlanner.Data.Seeders
{
    public class UserSeeder
    {
        // Seeder information
        private const int USER_ACCOUNTS_COUNT = 100;
        private const int BLOCKED_USER_ACCOUNTS_COUNT = 10;

        private static readonly List<string> _firstNames = new()
        {
            "James", "Olivia", "Liam", "Emma", "Noah", "Sophia", "Lucas", "Mia", "Ethan", "Amelia",
            "Daniel", "Isabella", "David", "Charlotte", "Gabriel", "Elena", "Mateo", "Sofia", "Omar", "Aisha",
            "Andrei", "Maria", "Alexandru", "Ioana", "Mihai", "Andreea", "Stefan", "Elisa", "Radu", "Ana",
            "Benjamin", "Ava", "Henry", "Harper", "Jack", "Evelyn", "Leo", "Grace", "Oscar", "Chloe",
            "William", "Lily", "Samuel", "Zoe", "Joseph", "Nora", "Adam", "Hannah", "Nathan", "Ella",
            "Michael", "Laura", "Thomas", "Julia", "Anthony", "Clara", "Christopher", "Alice", "Andrew", "Eva",
            "Carlos", "Lucia", "Diego", "Valentina", "Javier", "Camila", "Marco", "Giulia", "Luca", "Chiara",
            "Hugo", "Camille", "Louis", "Manon", "Felix", "Lena", "Jonas", "Greta", "Erik", "Freya",
            "Kenji", "Yuki", "Wei", "Mei", "Arjun", "Priya", "Rohan", "Ananya", "Hassan", "Fatima",
            "Ivan", "Anastasia", "Piotr", "Zofia", "Nikola", "Milena", "Yusuf", "Leyla", "Kwame", "Amara"
        };

        private static readonly List<string> _lastNames = new()
        {
            "Smith", "Johnson", "Williams", "Brown", "Jones", "Miller", "Davis", "Wilson", "Taylor", "Clark",
            "Anderson", "Thomas", "Jackson", "White", "Harris", "Thompson", "Young", "Walker", "Hall", "Allen",
            "Garcia", "Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Perez", "Sanchez", "Ramirez", "Torres",
            "Popescu", "Ionescu", "Popa", "Dumitrescu", "Stan", "Stoica", "Gheorghe", "Rusu", "Munteanu", "Matei",
            "Müller", "Schmidt", "Schneider", "Fischer", "Weber", "Meyer", "Wagner", "Becker", "Hoffmann", "Koch",
            "Rossi", "Russo", "Ferrari", "Esposito", "Bianchi", "Romano", "Colombo", "Ricci", "Marino", "Greco",
            "Martin", "Bernard", "Dubois", "Durand", "Moreau", "Laurent", "Simon", "Michel", "Lefebvre", "Leroy",
            "Novak", "Kowalski", "Nowak", "Horvat", "Petrov", "Ivanov", "Jansen", "Nielsen", "Hansen", "Larsson",
            "Kim", "Lee", "Park", "Chen", "Wang", "Li", "Zhang", "Liu", "Tanaka", "Sato",
            "Patel", "Sharma", "Singh", "Khan", "Ahmed", "Ali", "Silva", "Santos", "Okafor", "Mensah"
        };

        private static readonly List<string> _emailDomains = new()
        {
            "gmail.com", "yahoo.com", "outlook.com", "hotmail.com", "icloud.com", "live.com", "msn.com", "aol.com", "proton.me", "protonmail.com",
            "gmx.com", "gmx.de", "web.de", "mail.com", "zoho.com", "yandex.com", "yahoo.ro", "orange.fr", "libero.it", "comcast.net"
        };

        private static Dictionary<string, int> _userNamesGenerated = new();
        private static HashSet<string> _emailsGenerated = new();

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
                    Random random = new Random();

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

                    // Set the is blocked flag at random to true for some user accounts.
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

                        // Generate username
                        string firstName = _firstNames[random.Next(0, _firstNames.Count)];
                        string lastName = _lastNames[random.Next(0, _lastNames.Count)];
                        string userName = GenerateUserName(
                            firstName,
                            lastName
                        );

                        // Generate email
                        string userEmail = GenerateUserEmail(random, firstName, lastName);

                        // Create user
                        context.Users.AddRange(
                            new User
                            {
                                Id = userId,
                                UserName = userName,
                                DisplayName = firstName + "_" + lastName,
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

        private static string GenerateUserName(
            string firstName,
            string lastName
        )
        {
            string userName = firstName + "_" + lastName;
            int id;

            if (!_userNamesGenerated.TryGetValue(userName, out id))
            {
                id = 1;
            }
            else
            {
                id++;
            }

            _userNamesGenerated[userName] = id;
            return userName + id;
        }

        private static string GenerateUserEmail(
            Random random,
            string firstName,
            string lastName
        )
        {
            string userEmail = string.Empty;
            do
            {
                string userEmailDomain = _emailDomains[random.Next(0, _emailDomains.Count)];
                int patternNr = random.Next(1, 4);

                switch (patternNr)
                {
                    case 1:
                        userEmail = firstName + lastName + "@" + userEmailDomain;
                        break;
                    case 2:
                        userEmail = firstName + "." + lastName + "@" + userEmailDomain;
                        break;
                    case 3:
                        userEmail = firstName + "-" + lastName + "@" + userEmailDomain;
                        break;
                }

            } while (_emailsGenerated.Contains(userEmail));

            _emailsGenerated.Add(userEmail);
            return userEmail;
        }
    }
}
