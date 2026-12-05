using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProBix.Entity.TimeClock;

namespace ProBix.Model.TimeClock
{
    public class HolidayRequest
    {
        [Required]
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Holiday date as Unix milliseconds.
        /// </summary>
        [JsonPropertyName("date")]
        public long Date { get; set; }

        [JsonPropertyName("is_recurring_yearly")]
        public bool IsRecurringYearly { get; set; } = false;

        [JsonPropertyName("holiday_type")]
        public EHolidayType HolidayType { get; set; } = EHolidayType.PublicHoliday;

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Optional end date for creating multiple days of holiday at once.
        /// </summary>
        [JsonPropertyName("end_date")]
        public long? EndDate { get; set; }
    }
}
