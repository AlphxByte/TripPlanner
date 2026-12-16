using System.ComponentModel.DataAnnotations;
using TripPlanner.Controllers;
namespace TripPlanner.ViewModels;

public class ActivityViewModel : IValidatableObject
{
    public int Id { get; set; }

    public int TripId { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu")]
    [StringLength(50, ErrorMessage = "Titlul poate avea maxim 50 de caractere")]
    [Display(Name = "Titlu")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie")]
    [StringLength(1000, ErrorMessage = "Descrierea poate avea maxim 1000 de caractere")]
    [Display(Name = "Descriere")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Data de început este obligatorie")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Data de început")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Data de finalizare este obligatorie")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Data de finalizare")]
    public DateTime EndDate { get; set; }


    [Display(Name = "Linkuri media (unul pe linie)")]
    public string? MediaUrlsInput { get; set; }

    public List<string> GetMediaUrls() =>
        (MediaUrlsInput ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();


    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EndDate <= StartDate)
        {
            yield return new ValidationResult(
                "Data de finalizare trebuie să fie după data de început.",
                new[] { nameof(EndDate) });
        }

        // Momentan merge doar pe linkuri si doar de la youtube                                                                                                             (nu e monopolie, e prostie)

        var hasLink = GetMediaUrls().Count > 0;
        //var hasImage = Images is { Count: > 0 };
        //var hasVideo = Videos is { Count: > 0 };

        if (!hasLink )//&& !hasImage && !hasVideo)
        {
            yield return new ValidationResult(
                "Adaugă cel puțin un conținut media (link, imagine sau videoclip).",
                new[] { nameof(MediaUrlsInput) });
        }
    }
}