namespace TripPlanner.ViewModels;

public class AssignActivityViewModel
{
    public int ActivityId { get; set; }

    public string ActivityTitle { get; set; }

    public int TripId{ get; set; }

    public List<ParticipantOption> participants { get; set; } = new();

}


public class ParticipantOption
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAssigned { get; set; }
}