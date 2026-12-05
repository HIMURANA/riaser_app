using Microsoft.Extensions.Configuration;

namespace ProBix.Service
{
    /// <summary>
    /// On/off switch per WhatsApp event. Each event can be overridden in appsettings
    /// (<c>"WhatsAppNotifications": { "Notice": true }</c>); without an override the default below applies.
    /// Business decision (Nov 2026): only lead assignment, follow-up messages, the daily attendance
    /// report and the management report go out on WhatsApp — everything else stays in-app only.
    /// The daily attendance report, management report and the WhatsApp Inbox (staff chat replies)
    /// are not gated here: they are always on.
    /// </summary>
    public static class WhatsAppFeatures
    {
        public const string LeadAssigned = "LeadAssigned";
        public const string FollowUpReminder = "FollowUpReminder";
        public const string FollowUpMissed = "FollowUpMissed";
        /// Junk request to the reviewer, and junk approved to the seller.
        public const string LeadJunk = "LeadJunk";
        public const string Notice = "Notice";
        public const string Leave = "Leave";
        public const string Resignation = "Resignation";
        public const string Payslip = "Payslip";
        public const string BirthdayAnniversary = "BirthdayAnniversary";
        public const string HolidayReminder = "HolidayReminder";
        public const string Recruitment = "Recruitment";
        public const string Demo = "Demo";

        private static readonly IReadOnlyDictionary<string, bool> Defaults = new Dictionary<string, bool>
        {
            [LeadAssigned] = true,
            [FollowUpReminder] = true,
            [FollowUpMissed] = true,
            [LeadJunk] = true,
            [Notice] = false,
            [Leave] = false,
            [Resignation] = false,
            [Payslip] = false,
            [BirthdayAnniversary] = false,
            [HolidayReminder] = false,
            [Recruitment] = false,
            [Demo] = false,
        };

        public static bool IsEnabled(IConfiguration config, string feature) =>
            config.GetValue<bool?>($"WhatsAppNotifications:{feature}") ?? Defaults.GetValueOrDefault(feature, false);
    }
}
