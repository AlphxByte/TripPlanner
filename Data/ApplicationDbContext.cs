using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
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

            builder.Entity<UserActivity>()
                .HasKey(ua => new { ua.ActivityId, ua.UserId });

            builder.Entity<UserActivity>()
                .HasOne(ua => ua.Activity)
                .WithMany(a => a.AssignedUsers)
                .HasForeignKey(ua => ua.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserActivity>()
                .HasOne(ua => ua.User)
                .WithMany()
                .HasForeignKey(ua => ua.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // PK compusă pentru comentarii: (Id, ActivityId)
            builder.Entity<Comment>()
                .HasKey(c => new { c.Id, c.ActivityId });

            builder.Entity<Comment>()
                .Property(c => c.Id)
                .ValueGeneratedOnAdd();

            builder.Entity<Comment>()
                .HasOne(c => c.Activity)
                .WithMany(a => a.Comments)
                .HasForeignKey(c => c.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            // RESTRICT pe id_user - evită multiple cascade paths
            builder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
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

    
        public DbSet<Activity> Activities { get; set; }
        public DbSet<ActivityMedia> ActivityMedia { get; set; }
        public DbSet<UserActivity> UserActivities { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Item> Items { get; set; }

        public DbSet<TripSummary> TripSummaries { get; set; }
        public DbSet<TripItem> TripsItems { get; set; }
    }
}
