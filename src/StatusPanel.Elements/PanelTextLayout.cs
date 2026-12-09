using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StatusPanelElements
{
    public static class PanelTextLayout
    {
        static readonly Regex tags = new Regex("<[^>]+>");
        public static string Plain(string text) { return tags.Replace(text ?? "", ""); }
        public static List<string> Wrap(string text, float width, Func<string, float> measure)
        {
            List<string> result = new List<string>();
            foreach (string line in Plain(text).Replace("\r", "").Split('\n'))
            {
                if (line.Length == 0) { result.Add(""); continue; }
                int start = 0;
                while (start < line.Length)
                {
                    int low = 1, high = line.Length - start, take = 1;
                    while (low <= high)
                    {
                        int middle = low + (high - low) / 2;
                        if (measure(line.Substring(start, middle)) <= width) { take = middle; low = middle + 1; }
                        else high = middle - 1;
                    }
                    // Never split a UTF-16 surrogate pair at a wrapping boundary.
                    if (start + take < line.Length && char.IsHighSurrogate(line[start + take - 1])) take = Math.Max(1, take - 1);
                    if (take == 1 && char.IsHighSurrogate(line[start]) && start + 1 < line.Length) take = 2;
                    result.Add(line.Substring(start, take)); start += take;
                }
            }
            return result;
        }
        public static string Compact(string text, bool skill)
        {
            string[] lines = Plain(text).Replace("\r", "").Split('\n');
            int count = Math.Min(skill ? 3 : 1, lines.Length);
            return string.Join("\n", lines, 0, count).Trim();
        }
        public static int ClampOffset(int offset, int count, int capacity)
        { return Math.Max(0, Math.Min(offset, Math.Max(0, count - Math.Max(1, capacity)))); }
    }
}
