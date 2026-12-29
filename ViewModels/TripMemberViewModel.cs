using TripPlanner.Models;

namespace TripPlanner.ViewModels
{
    public class TripMemberViewModel
    {
        public User User { get; set; } = new User();
        public bool IsBlocked { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
