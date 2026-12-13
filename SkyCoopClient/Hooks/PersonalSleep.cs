using System;

namespace SkyCoopClient
{
    // Character recovery advances independently of world time.
    internal sealed class PersonalSleep
    {
        internal const double SecondsPerSleepHour = 15.0;
        internal const double RecoveryHours = 8.0;
        internal const double MissingConditionFraction = 0.80;
        internal readonly double Hours;
        internal readonly double Duration;
        private readonly double conditionBudget;
        private double elapsed;

        internal PersonalSleep(double hours, double startingCondition, double maxCondition)
        {
            Hours = Math.Clamp(double.IsFinite(hours) ? hours : 1, 1, 12);
            Duration = Hours * SecondsPerSleepHour;
            double missing = Math.Max(0, maxCondition - startingCondition);
            conditionBudget = double.IsFinite(missing)
                ? missing * MissingConditionFraction * Math.Min(1, Hours / RecoveryHours)
                : 0;
        }

        internal bool Complete => elapsed >= Duration;

        internal (float SleepGameSeconds, float Condition) Advance(double realSeconds, bool canHeal)
        {
            if (!double.IsFinite(realSeconds) || realSeconds <= 0 || Complete) return (0, 0);
            // Do not pay a whole sleep's worth after a hitch, minimized game, or resume.
            double step = Math.Min(Math.Min(realSeconds, 0.25), Duration - elapsed);
            elapsed += step;
            return ((float)(step * 3600 / SecondsPerSleepHour),
                    canHeal ? (float)(conditionBudget * step / Duration) : 0);
        }
    }
}

