using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class TripSummary
{
    public int Id { get; set; }

    public int TripId { get; set; }
    public virtual Trip? Trip { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string SourcePrompt { get; set; } = string.Empty;
}