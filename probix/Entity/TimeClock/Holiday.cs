using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace ProBix.Entity.TimeClock
{
    [Table("holidays")]
    public class Holiday : BaseEntity
    {
        [Required]
        [StringLength(255)]
        [Column("name")]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The holiday date stored as Unix milliseconds (UTC).
        /// </summary>
        [Column("date")]
        [JsonPropertyName("date")]
        public long Date { get; set; }

        /// <summary>
        /// If true the holiday repeats every year on the same month/day.
        /// </summary>
        [Column("is_recurring_yearly")]
        [JsonPropertyName("is_recurring_yearly")]
        public bool IsRecurringYearly { get; set; } = false;

        [Column("holiday_type")]
        [JsonPropertyName("holiday_type")]
        public EHolidayType HolidayType { get; set; } = EHolidayType.PublicHoliday;

        [Column("description")]
        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EHolidayType
    {
        PublicHoliday,
        CustomHoliday
    }
}
