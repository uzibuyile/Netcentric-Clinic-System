using System;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;

namespace clinic_management_web.Accounts
{
    public static class AccountFailureText
    {
        public static string Describe(Exception exception, string screen)
        {
            var problem = exception as AccountProblem;
            if (problem != null)
                return problem.Message;
            var ex = exception.GetBaseException();
            var sql = ex as SqlException;
            if (sql != null)
            {
                if (sql.Message.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Database certificate check failed.";
                switch (sql.Number)
                {
                    case -2:
                        return "Clinic connection timed out.";
                    case 2:
                    case 26:
                    case 53:
                    case 11001:
                        return "Clinic server cannot be reached.";
                    case 18456:
                        return "Database sign-in was rejected.";
                    case 4060:
                        return "Clinic database cannot be opened.";
                    case 207:
                        return "A database column is missing.";
                    case 208:
                        return "A database table or view is missing.";
                    case 2812:
                        return "A database procedure is missing.";
                    case 1205:
                        return "Save conflict; reload the record.";
                    case 50030:
                    case 51401:
                        return "The schedule is busy; try again.";
                    case 51402:
                        return "New appointments must start as Booked.";
                    case 51403:
                        return "Patient, doctor or booking time is unavailable.";
                    case 51404:
                        return "The patient or doctor has an overlapping visit.";
                    case 51405:
                        return "This booking request already has different details.";
                    case 51406:
                        return "This appointment status change is not permitted.";
                    case 51407:
                        return "Arrival time is outside the check-in window.";
                    case 51408:
                        return "This appointment changed; reload it.";
                    case 51409:
                        return "This account cannot change its owner.";
                    case 2601:
                    case 2627:
                        if (sql.Message.Contains("UX_Person_IdNumber"))
                            return "ID number is already registered.";
                        if (sql.Message.Contains("UQ_PersonContact_Global"))
                            return sql.Message.Contains("Email") ? "Email is already registered." : sql.Message.Contains("Phone") ? "Cellphone is already registered." : "Contact is already registered.";
                        return "Account already exists.";
                    case 547:
                        return sql.Message.Contains("FOREIGN KEY") ? "Related clinic record is missing." : "Record violates a database rule.";
                    case 51430:
                    case 51431:
                    case 51432:
                        return "Account changed; reload the page.";
                    case 51400:
                        return "Verify the replacement contact.";
                    default:
                        return "Database error " + sql.Number + ".";
                }
            }

            var smtp = ex as SmtpException;
            if (smtp != null)
                return smtp.StatusCode == SmtpStatusCode.GeneralFailure ? "Email server connection failed." : "Email server rejected delivery.";
            var web = ex as WebException;
            if (web != null)
                return web.Status == WebExceptionStatus.Timeout ? "Delivery connection timed out." : "Delivery server connection failed.";
            if (ex is UnauthorizedAccessException)
                return "This action is not permitted.";
            if (ex is ArgumentException)
            {
                if (ex.Message.Contains("Invalid token"))
                    return "Verification code is invalid.";
                if (ex.Message.Length <= 40 && !ex.Message.Contains("\n") && !ex.Message.Contains("\r"))
                    return ex.Message;
                if (ex.Message.Contains("Password"))
                    return "Password validation was rejected.";
            }

            // Preserve the observed failure type for unclassified faults; never invent a cause or expose a stack/SQL message.
            string operation = screen == "Login" ? "Sign-in" : screen == "Register" ? "Registration" : screen == "Forgot" ? "Recovery" : screen == "ManagePassword" ? "Password change" : "Account";
            string type = ex.GetType().Name.Replace("Exception", "");
            return operation + ": " + (type.Length > 21 ? ex.HResult.ToString("X8") : type) + ".";
        }
    }
}
