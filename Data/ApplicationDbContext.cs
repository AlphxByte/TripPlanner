using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Models;

namespace TripPlanner.Data
{
    public class ApplicationDbContext : IdentityDbContext<User>
    { 
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {

        }

        public DbSet<Trip> Trips { get; set; }

        public DbSet<UserTrip> UsersTrips { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Primary key for UserTrip
            builder.Entity<UserTrip>()
                .HasKey(ut => new
                {
                    ut.UserId,
                    ut.TripId
                })
                .IsClustered(false);

            // User 1:M UserTrips
            builder.Entity<UserTrip>()
                .HasOne(ut => ut.User)
                .WithMany(u => u.UsersTrips)
                .HasForeignKey(ut => ut.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Trip 1:M UserTrips
            builder.Entity<UserTrip>()
                .HasOne(ut => ut.Trip)
                .WithMany(t => t.UsersTrips)
                .HasForeignKey(ut => ut.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            // User 1:M Trips
            builder.Entity<Trip>()
                .HasOne(t => t.Organizer)
                .WithMany(u => u.OrganizedTrips)
                .HasForeignKey(t => t.OrganizerId)
                .OnDelete(DeleteBehavior.NoAction); // Only delete cascade throught the UsersTrips table
        }
    }
}
