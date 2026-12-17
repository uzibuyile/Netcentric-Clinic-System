using System;
using System.Globalization;

namespace clinic_management_web.Notifications.Email
{
    public sealed class AppointmentEmailMessage
    {
        public string Subject { get; private set; }
        public string Body { get; private set; }
        internal AppointmentEmailMessage(string subject, string body) { Subject = subject; Body = body; }
    }

    public static class AppointmentEmailTemplates
    {
        public static AppointmentEmailMessage Create(string kind, int appointmentId, DateTime date, TimeSpan time,
            DateTime? previousDate = null, TimeSpan? previousTime = null)
        {
            if (appointmentId <= 0) throw new ArgumentException("An appointment reference is required.");
            string heading, action, subject;
            switch (kind)
            {
                case "Created":
                    subject = "Appointment booking confirmed | Reservoir Hills Clinic";
                    heading = "Your appointment booking is confirmed.";
                    action = "Sign in to your clinic account to view this appointment. If your plans change, check the available rescheduling or cancellation options.";
                    break;
                case "Rescheduled":
                    subject = "Appointment rescheduled | Reservoir Hills Clinic";
                    heading = "Your appointment has been rescheduled. Please use the new date and time below.";
                    action = "The previous slot is no longer your appointment time. Sign in to your clinic account to review the updated booking.";
                    break;
                case "Cancelled":
                    subject = "Appointment cancellation confirmed | Reservoir Hills Clinic";
                    heading = "Your appointment has been cancelled. You do not need to attend this slot.";
                    action = "To arrange another visit, sign in to your clinic account to check available appointments or contact reception.";
                    break;
                case "Reminder":
                    subject = "Appointment reminder | Reservoir Hills Clinic";
                    heading = "This is a reminder of your upcoming appointment.";
                    action = "Please check the date and time before travelling. If you cannot attend, sign in to check your options or contact reception.";
                    break;
                case "Missed":
                    subject = "Missed appointment follow-up | Reservoir Hills Clinic";
                    heading = "Your appointment is recorded as missed.";
                    action = "If you still need a visit, sign in to arrange another appointment or contact reception. If you attended, please contact reception so the appointment record can be checked.";
                    break;
                default:
                    throw new ArgumentException("Unsupported appointment email type.");
            }

            var body = heading + "\n\nAppointment reference: #" + appointmentId.ToString(CultureInfo.InvariantCulture)
                + "\nDate: " + date.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture)
                + "\nTime: " + time.ToString("hh\\:mm", CultureInfo.InvariantCulture) + " (South Africa time, SAST)";
            if (kind == "Rescheduled" && previousDate.HasValue && previousTime.HasValue)
                body += "\n\nPrevious date: " + previousDate.Value.ToString("dd MMMM yyyy", CultureInfo.InvariantCulture)
                    + "\nPrevious time: " + previousTime.Value.ToString("hh\\:mm", CultureInfo.InvariantCulture) + " (SAST)";
            body += "\n\n" + action + "\n\nPlease use your clinic account for the latest appointment details."
                + "\n\nReservoir Hills Clinic";
            if (body.Length > 1000) throw new InvalidOperationException("Appointment email exceeds the notification storage limit.");
            return new AppointmentEmailMessage(subject, body);
        }
    }
}
