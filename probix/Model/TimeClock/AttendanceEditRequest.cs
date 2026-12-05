using System.Text.Json.Serialization;

namespace ProBix.Model.TimeClock
{
    public class AttendanceEditRequest
    {
        [JsonPropertyName("clock_start_time")]
        public long? ClockStartTime { get; set; }

        [JsonPropertyName("clock_end_time")]
        public long? ClockEndTime { get; set; }

        // Client-local day window (ms). Lets the server target the same calendar day the user sees,
        // regardless of the server's own time zone.
        [JsonPropertyName("day_start")]
        public long? DayStart { get; set; }

        [JsonPropertyName("day_end")]
        public long? DayEnd { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }
}
