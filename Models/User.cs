using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TripPlanner.Models
{
    [Table("Users")]
    public class User : IdentityUser
    {
        /// <summary>
        /// Public name of a user displayed in the app. The full username of 
        /// a user is stored inside UserName column in AspNetUsers table and 
        /// it has the following pattern: display_name + id. 
        /// </summary>

        [Column("display_name")]
        [Required]
        [MaxLength(50)]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Flag to decide if a user is blocked due to violation 
        /// of rules regarding the usage of the app.
        /// </summary>

        [Column("is_blocked")]
        public bool IsBlocked { get; set; } = false;
    }
}
