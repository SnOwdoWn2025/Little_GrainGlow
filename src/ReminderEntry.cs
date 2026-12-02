using System;
using System.Globalization;

namespace SuiGuang
{
    internal sealed class ReminderEntry
    {
        internal const int TextLimit = 120;
        internal readonly string Text;
        internal readonly DateTime DueUtc;

        internal ReminderEntry(string text, DateTime dueUtc)
        {
            Text = text;
            DueUtc = dueUtc;
        }

        internal static ReminderEntry Read(string data)
        {
            int split = data.IndexOf('\n');
            long ticks;
            if (split <= 0 || !Int64.TryParse(data.Substring(0, split), NumberStyles.None,
                CultureInfo.InvariantCulture, out ticks) || ticks <= 0 || ticks > DateTime.MaxValue.Ticks)
                return null;
            string text = data.Substring(split + 1).Trim();
            return text.Length == 0 || text.Length > TextLimit
                ? null : new ReminderEntry(text, new DateTime(ticks, DateTimeKind.Utc));
        }

        internal string StoredForm()
        {
            return DueUtc.Ticks.ToString(CultureInfo.InvariantCulture) + "\n" + Text;
        }
    }
}
