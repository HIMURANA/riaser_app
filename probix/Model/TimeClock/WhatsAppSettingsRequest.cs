using System.Text.Json.Serialization;

namespace ProBix.Model.TimeClock
{
    public class WhatsAppSettingsRequest
    {
        [JsonPropertyName("company_name")]
        public string? CompanyName { get; set; }

        [JsonPropertyName("company_logo_url")]
        public string? CompanyLogoUrl { get; set; }

        [JsonPropertyName("md_whatsapp_number")]
        public string? MdWhatsAppNumber { get; set; }

        [JsonPropertyName("chairman_whatsapp_number")]
        public string? ChairmanWhatsAppNumber { get; set; }

        [JsonPropertyName("additional_numbers")]
        public string? AdditionalNumbers { get; set; }

        [JsonPropertyName("report_enabled")]
        public bool? ReportEnabled { get; set; }

        [JsonPropertyName("report_time_hour")]
        public int? ReportTimeHour { get; set; }
    }
}
