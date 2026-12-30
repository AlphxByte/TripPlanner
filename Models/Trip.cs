using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TripPlanner.Validations;

namespace TripPlanner.Models
{
    [Table("Trips")]
    public class Trip
    {
        /// <summary>
        /// Unique primary key identifier of the trip.
        /// </summary>

        [Key]
        [Column("id_trip")]
        public int Id { get; set; }

        /// <summary>
        /// Foreign key referencing the user who created the and organizes the trip.
        /// </summary>

        [Column("id_organizer")]
        public string? OrganizerId { get; set; } = string.Empty;
        
        /// <summary>
        /// Navigation property to the organizer User entity.
        /// </summary>
        
        [ForeignKey("OrganizerId")]
        public virtual User? Organizer { get; set; }

        /// <summary>
        /// Title of the trip. Required field.
        /// </summary>

        [Column("title")]
        [Required(ErrorMessage = "Trip title is required.")]
        [MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Destionation of the trip. Required field.
        /// </summary>

        [Column("destination")]
        [Required(ErrorMessage = "Trip destination is required.")]
        [MaxLength(150)]
        public string Destination {  get; set; } = string.Empty;

        /// <summary>
        /// Detailed description and general notes about the trip. Required field.
        /// </summary>
        
        [Column("description")]
        [Required(ErrorMessage = "Description is required.")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Scheduled start date of the trip. Required field.
        /// </summary>

        [Column("start_date")]
        [Required(ErrorMessage = "Start date is required")]
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Scheduled end date of the trip. Must be greater or equal to StartDate. Required field.
        /// </summary>

        [Column("end_date")]
        [Required(ErrorMessage = "End date is required")]
        [DateGreaterThan(nameof(StartDate), ErrorMessage = "End date must be after start date.")]
        public DateTime EndDate { get; set; }

        /// <summary>
        /// UTC timestamp recording when the trip was created.
        /// </summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Navigation property to the UsersTrips entity.
        /// </summary>
        public virtual ICollection<UserTrip> UsersTrips { get; set; } = new List<UserTrip>();

        /// <summary>
        /// Navigation property to the Activities entity.
        /// </summary>
        public ICollection<Activity> Activities { get; set; } = new List<Activity>();

        /// <summary>
        /// Navigation property to the TripsItems entity.
        /// </summary>
        public virtual ICollection<TripItem> TripsItems { get; set; } = new List<TripItem>();
    }
}
