using TripPlanner.Models;

namespace TripPlanner.ViewModels;

public class TripActivitiesViewModel
{
    public int TripId { get; set; }
    public bool IsOrganizer { get; set; }
    public IEnumerable<Activity> Activities { get; set; } = Enumerable.Empty<Activity>();
}