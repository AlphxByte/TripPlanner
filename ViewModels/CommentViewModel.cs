using System.ComponentModel.DataAnnotations;

namespace TripPlanner.ViewModels;

public class CommentViewModel
{
    public int Id { get; set; }
    public int ActivityId { get; set; }

    [Required(ErrorMessage = "The Comment cannot be empty.")]
    [StringLength(2000, ErrorMessage = "The comment can be up to 2,000 characters long.")]
    [Display(Name = "Comment")]
    public string Content { get; set; } = string.Empty;
}