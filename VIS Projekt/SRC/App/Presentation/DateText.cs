using System.Globalization;

namespace ServisniEvidence.Presentation
{
    public static class DateText
    {
        public static string Format(DateTime? value)
        {
            if (!value.HasValue)
            {
                return "-";
            }

            return value.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }

        public static DateTime? Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            DateTime date;
            if (DateTime.TryParseExact(text.Trim(), "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return date;
            }

            return null;
        }
    }
}
