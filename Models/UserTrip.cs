using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TripPlanner.Models
{
    [Table("UsersTrips")]
    public class UserTrip
    {
        [Column("id_user")]
        public string? UserId { get; set; } = string.Empty;

        [Column("id_trip")]
        public int? TripId { get; set; }

        [Column("joined_at")]
        [Required]
        public DateTime JoinedAt { get; set; }

        public virtual User? User { get; set; }

        public virtual Trip? Trip { get; set; }
    }
}
