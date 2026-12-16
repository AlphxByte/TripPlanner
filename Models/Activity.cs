using System.ComponentModel.DataAnnotations;
using TripPlanner.Validations;

namespace TripPlanner.Models;

public class Activity
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu")]
    [StringLength(50)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie")]
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    public ActivityStatus Status { get; set; } = ActivityStatus.ToDo;

    [Required]
    [DataType(DataType.DateTime)]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.DateTime)]
    public DateTime EndDate { get; set; }

    
    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    
    public string OrganizerId { get; set; } = string.Empty;

    public ICollection<ActivityMedia> Media { get; set; } = new List<ActivityMedia>();
    public ICollection<UserActivity> AssignedUsers { get; set; } = new List<UserActivity>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}