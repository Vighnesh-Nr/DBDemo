using System;
using System.Collections.Generic;
using System.Configuration;

namespace Models
{
    public static class DownTimeHelper
    {
        // ✅ AM/PM SAFE PARSE
        public static TimeSpan GetStart()
        {
            return DateTime.Parse(ConfigurationManager.AppSettings["DownTimeStart"]).TimeOfDay;
        }

        public static TimeSpan GetEnd()
        {
            return DateTime.Parse(ConfigurationManager.AppSettings["DownTimeEnd"]).TimeOfDay;
        }

        // 🔴 DOWNTIME CHECK
        public static bool IsDownTime()
        {
            var now = DateTime.Now.TimeOfDay;
            var start = GetStart();
            var end = GetEnd();

            return now >= start && now <= end;
        }

        // 🔥 ALL WARNING TIMES (1h15, 45, 30, 15)
        public static List<TimeSpan> GetWarningSlots()
        {
            var start = GetStart();

            return new List<TimeSpan>
            {
                start.Add(TimeSpan.FromMinutes(-75)),
                start.Add(TimeSpan.FromMinutes(-45)),
                start.Add(TimeSpan.FromMinutes(-30)),
                start.Add(TimeSpan.FromMinutes(-15))
            };
        }

        // ⏰ CHECK IF CURRENT TIME MATCHES SLOT
        public static bool IsWarningNow()
        {
            var now = DateTime.Now.TimeOfDay;

            foreach (var slot in GetWarningSlots())
            {
                if (now >= slot && now < slot.Add(TimeSpan.FromMinutes(1)))
                {
                    return true;
                }
            }

            return false;
        }

        // ⚠️ 30 MIN BEFORE (LOGIN WARNING)
        public static bool Is30MinBeforeDownTime()
        {
            var now = DateTime.Now.TimeOfDay;
            var start = GetStart();

            return now >= start.Add(TimeSpan.FromMinutes(-30)) && now < start;
        }
    }
}