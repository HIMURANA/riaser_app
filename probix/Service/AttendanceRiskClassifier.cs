using ProBix.Entity.TimeClock;
using ProBix.Model.TimeClock;

namespace ProBix.Service
{
    /// <summary>
    /// Turns a period's attendance rate/late/absent/leave counts into a risk tier, using thresholds
    /// configurable on TimeClockSettings (edited from the Time Clock Settings screen) so HR can
    /// tune the rule without a code change. Falls back to sensible defaults when unset.
    ///
    /// Danger and Warning are "any of" thresholds (crossing one is enough); VeryGood requires all
    /// four conditions at once. Checked worst-first so the numbers never overlap ambiguously.
    /// </summary>
    public static class AttendanceRiskClassifier
    {
        public static ERiskLevel Classify(decimal attendanceRatePercent, int lateCount, int absentDays, int leaveDays, TimeClockSettings? settings)
        {
            var dangerRate = settings?.DangerRateThreshold ?? 70;
            var dangerLate = settings?.DangerLateCount ?? 7;
            var dangerAbsent = settings?.DangerAbsentDays ?? 4;
            var dangerLeave = settings?.DangerLeaveDays ?? 5;

            var warningRate = settings?.WarningRateThreshold ?? 80;
            var warningLate = settings?.WarningLateCount ?? 5;
            var warningAbsent = settings?.WarningAbsentDays ?? 2;
            var warningLeave = settings?.WarningLeaveDays ?? 2;

            var veryGoodRate = settings?.VeryGoodRateThreshold ?? 90;
            var veryGoodLate = settings?.VeryGoodLateCount ?? 3;

            if (attendanceRatePercent < dangerRate || lateCount >= dangerLate || absentDays >= dangerAbsent || leaveDays >= dangerLeave)
                return ERiskLevel.Danger;

            if (attendanceRatePercent < warningRate || lateCount >= warningLate || absentDays >= warningAbsent || leaveDays >= warningLeave)
                return ERiskLevel.Warning;

            if (attendanceRatePercent >= veryGoodRate && lateCount < veryGoodLate && absentDays == 0 && leaveDays == 0)
                return ERiskLevel.VeryGood;

            return ERiskLevel.Good;
        }
    }
}
