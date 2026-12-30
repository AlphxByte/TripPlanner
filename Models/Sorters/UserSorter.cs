namespace TripPlanner.Models.Sorters
{
    public class UserSorter
    {
        // (apply filter flag, ascending flag)
        public (bool, bool) Name { get; set; } = (false, true);

        public (bool, bool) UserName { get; set; } = (false, true);

        public (bool, bool) Email { get; set; } = (false, true);

        public (bool, bool) JoinedAt { get; set; } = (false, true);
    }
}
