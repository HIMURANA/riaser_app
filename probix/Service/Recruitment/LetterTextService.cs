using ProBix.Entity.Recruitment;
using System.Globalization;

namespace ProBix.Service.Recruitment
{
    public class LetterTextContext
    {
        public string CandidateName { get; set; } = "";
        public string Designation { get; set; } = "";
        public string? Department { get; set; }
        public decimal Salary { get; set; }
        public long? JoiningDate { get; set; }
        public long? ValidUntil { get; set; }
        public string CompanyName { get; set; } = "";
    }

    /// Default wording for offer and appointment letters. HR can edit the text before saving, so these are
    /// starting points — the legal wording should be reviewed by the company's own adviser.
    public static class LetterTextService
    {
        public static string FormatDate(long? utcMidnightMs) =>
            utcMidnightMs.HasValue
                ? DateTimeOffset.FromUnixTimeMilliseconds(utcMidnightMs.Value).UtcDateTime.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"))
                : "[date]";

        public static string FormatSalary(decimal salary) => "BDT " + salary.ToString("N0", CultureInfo.InvariantCulture);

        public static string Render(ELetterType type, LetterTextContext c)
        {
            var dept = string.IsNullOrWhiteSpace(c.Department) ? "" : $" in the {c.Department} department";
            var company = string.IsNullOrWhiteSpace(c.CompanyName) ? "the Company" : c.CompanyName;

            return type == ELetterType.Offer
                ? $"Dear {c.CandidateName},\n\n" +
                  $"We are pleased to offer you the position of {c.Designation}{dept} at {company}. Following your interviews, we were impressed by your skills and experience and believe you will be a valuable addition to our team.\n\n" +
                  "The main terms of this offer are:\n" +
                  $"- Position: {c.Designation}\n" +
                  $"- Monthly gross salary: {FormatSalary(c.Salary)}\n" +
                  $"- Expected joining date: {FormatDate(c.JoiningDate)}\n\n" +
                  $"This offer is valid until {FormatDate(c.ValidUntil)}. To accept, please sign the acceptance section of this letter and return a copy, or confirm by replying to the email that delivered it. A formal letter of appointment will follow once you accept.\n\n" +
                  "We look forward to welcoming you to the team."
                : $"Dear {c.CandidateName},\n\n" +
                  $"Further to your acceptance of our offer, we are pleased to confirm your appointment as {c.Designation}{dept} at {company}, effective from {FormatDate(c.JoiningDate)}.\n\n" +
                  "The main terms of your appointment are:\n" +
                  $"- Designation: {c.Designation}\n" +
                  $"- Monthly gross salary: {FormatSalary(c.Salary)}\n" +
                  $"- Date of joining: {FormatDate(c.JoiningDate)}\n\n" +
                  "Your employment is subject to the company's policies and procedures as in force from time to time, and to the terms discussed during the recruitment process. Please report to the HR department on your joining date with the documents requested.\n\n" +
                  "Please sign the acceptance section of this letter and return a copy to confirm that you accept these terms.\n\n" +
                  "We wish you a successful career with us.";
        }

        public static string Title(ELetterType type) => type == ELetterType.Offer ? "Offer of Employment" : "Letter of Appointment";

        public static string Prefix(ELetterType type) => type == ELetterType.Offer ? "OL" : "AL";
    }
}
