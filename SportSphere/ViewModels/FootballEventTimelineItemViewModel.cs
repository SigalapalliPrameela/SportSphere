
namespace SportSphere.ViewModels
{
    public class FootballEventTimelineItemViewModel
    {
        public int EventId { get; set; }

        public string EventName { get; set; } = string.Empty;

        public string TeamName { get; set; } = string.Empty;

        public string PlayerName { get; set; } = string.Empty;

        public string EventTime { get; set; } = string.Empty;

        public DateTime RecordedAtUtc { get; set; }
    }
}
