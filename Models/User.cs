using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TripPlanner.Models
{
    [Table("Users")]
    public class User : IdentityUser
    {
        [Column("display_name")]
        [Required]
        [MaxLength(50)]
        public string DisplayName { get; set; } = string.Empty;

        [Column("is_blocked")]
        public bool IsBlocked { get; set; } = false;
    }
}
