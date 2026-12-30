using System.ComponentModel.DataAnnotations;
using TripPlanner.Models;

namespace TripPlanner.ViewModels;

public class ActivityViewModel : IValidatableObject
{
    public int Id { get; set; }

    public int TripId { get; set; }

    [Required(ErrorMessage = "Title is required")]
    [StringLength(50, ErrorMessage = "The title can be up to 50 characters long.")]
    [Display(Name = "Title")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(1000, ErrorMessage = "The description can be up to 1,000 characters long.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start Date is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "End Date is required.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "EndDate")]
    public DateTime EndDate { get; set; }

    [Display(Name = "Status")]
    public ActivityStatus Status { get; set; }

    [Display(Name = "Media Links")]
    public string? MediaUrlsInput { get; set; }

    public List<string> GetMediaUrls() =>
        (MediaUrlsInput ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

    // S2-09
    [Display(Name = "Images")]
    public List<IFormFile>? Images { get; set; } = new();

    [Display(Name = "Videos")]
    public List<IFormFile>? Videos { get; set; } = new();


    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndDate <= StartDate)
        {
            yield return new ValidationResult(
                "End Date must be after start date.",
                new[] { nameof(EndDate) });
        }


        var hasLink = GetMediaUrls().Count > 0;
        var hasImage = Images is { Count: > 0 };
        var hasVideo = Videos is { Count: > 0 };

        if (Id == 0 && !hasLink && !hasImage && !hasVideo)
        {
            yield return new ValidationResult(
                "Add at least one media(links, images or videos)",
                new[] { nameof(MediaUrlsInput) });
        }
    }
}