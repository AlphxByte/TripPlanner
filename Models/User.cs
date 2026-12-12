using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TripPlanner.Models
{
    [Table("Users")]
    public class User : IdentityUser
    {
        /// <summary>
        /// The name of the user inside the app (see UserName column for the exact username)
        /// </summary>
        [Column("display_name")]
        [Required]
        [MaxLength(50)]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Flag for checking if a user is blocked or not
        /// </summary>
        [Column("is_blocked")]
        public bool IsBlocked { get; set; } = false;

        public virtual ICollection<Trip> OrganizedTrips { get; set; } = new List<Trip>();

        public virtual ICollection<UserTrip> UsersTrips { get; set; } = new List<UserTrip>();
    }
}
