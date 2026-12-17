using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using clinic_management_web.Data;

namespace clinic_management_web
{
    public static class SchedulingPolicy
    {
        public const int DurationMinutes = 60;
        public static DateTime ClinicNow
        {
            get
            {
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("South Africa Standard Time"));
            }
        }

        private static TimeSpan[] Hours(DateTime date)
        {
            using (var c = new SqlConnection(DatabaseHelper.ConnectionString))
            using (var cmd = new SqlCommand("SELECT OpensAt,ClosesAt FROM dbo.OpeningHours WHERE IsoWeekday=@Day AND IsClosed=0", c))
            {
                cmd.Parameters.Add("@Day", SqlDbType.Int).Value = ((int)date.DayOfWeek + 6) % 7 + 1;
                c.Open();
                using (var r = cmd.ExecuteReader())
                    return r.Read() ? new[]
                    {
                        r.GetTimeSpan(0),
                        r.GetTimeSpan(1)
                    }

                    : null;
            }
        }

        private static string ValidateWithHours(DateTime date, TimeSpan time, DateTime now, TimeSpan[] hours)
        {
            if (date.Date + time <= now)
                return "Choose a future appointment date and time.";
            if (date.Date > now.Date.AddYears(1))
                return "Appointments can be booked up to one year ahead.";
            if (hours == null)
                return "The clinic is closed on this date.";
            if (time < hours[0] || time + TimeSpan.FromMinutes(DurationMinutes) > hours[1] || time.Ticks % TimeSpan.FromMinutes(30).Ticks != 0)
                return "Choose an available time within clinic opening hours.";
            return null;
        }

        public static string Validate(DateTime date, TimeSpan time, DateTime now)
        {
            return ValidateWithHours(date, time, now, Hours(date));
        }

        public static IEnumerable<TimeSpan> Candidates(DateTime date, string shift)
        {
            if (!string.Equals(shift, "FullDay", StringComparison.Ordinal))
                yield break;
            var hours = Hours(date);
            if (hours == null)
                yield break;
            var now = ClinicNow;
            for (var slot = hours[0]; slot + TimeSpan.FromMinutes(DurationMinutes) <= hours[1]; slot += TimeSpan.FromMinutes(30))
                if (ValidateWithHours(date, slot, now, hours) == null)
                    yield return slot;
        }

        public static bool Overlaps(TimeSpan first, TimeSpan second)
        {
            return Math.Abs((first - second).TotalMinutes) < DurationMinutes;
        }

        public static bool CanPatientChange(string status, DateTime start)
        {
            return string.Equals(status, "Booked", StringComparison.Ordinal) && start > ClinicNow;
        }
    }
}
