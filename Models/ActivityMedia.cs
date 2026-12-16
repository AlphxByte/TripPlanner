using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class ActivityMedia
{
    public int Id { get; set; }

    [Required]
    public MediaType MediaType { get; set; }

    // Pentru Image/UploadedVideo: calea relativă în wwwroot (ex: "/uploads/images/abc123.jpg")
    // Pentru EmbeddedVideo: URL-ul complet YouTube/Vimeo
    [Required]
    [StringLength(500)]
    public string Url { get; set; } = string.Empty;

    [StringLength(255)]
    public string? OriginalName { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    
    public int ActivityId { get; set; }
    public Activity Activity { get; set; } = null!;
}