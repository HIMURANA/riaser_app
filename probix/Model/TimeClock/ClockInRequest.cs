using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Model.TimeClock
{
    public class ClockInRequest
    {

        [Required]
        [JsonPropertyName("clockin_latitude")]
        public decimal ClockinLatitude { get; set; }

        [Required]
        [JsonPropertyName("clockin_longitude")]
        public decimal ClockinLongitude { get; set; }
    }

    public class ClockOutRequest
    {
        [Key]
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [Required]
        [JsonPropertyName("clockout_latitude")]
        public decimal ClockoutLatitude { get; set; }

        [Required]
        [JsonPropertyName("clockout_longitude")]
        public decimal ClockoutLongitude { get; set; }
    }

    public class BreakOnRequest
    {

        [Required]
        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [Required]
        [JsonPropertyName("time_clock_id")]
        public int TimeClockId { get; set; }
    }

    public class BreakOutRequest
    {
        [Key]
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }
    }
}
