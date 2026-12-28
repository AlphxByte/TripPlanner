namespace TripPlanner.Models.Filters
{
    public class UserFilter
    {
        public string? Name { get; set; }
        public string? EmailDomain { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool? IsBlocked { get; set; }
    }
}
