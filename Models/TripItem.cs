using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace TripPlanner.Models
{
    [Table("TripsItems")]
    [PrimaryKey(nameof(ItemId), nameof(TripId))]
    public class TripItem
    {
        [Column("id_item")]
        public int ItemId { get; set; }

        public virtual Item? Item { get; set; }

        [Column("id_trip")]
        public int TripId { get; set; }

        public virtual Trip? Trip { get; set; }

        [Column("id_user_ready")]
        public string? UserReadyId { get; set; } = null;

        public virtual User? UserReady { get; set; }

        [Column("is_ready")]
        public bool IsReady { get; set; } = false;
    }
}
