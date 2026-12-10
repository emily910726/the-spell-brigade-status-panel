using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace StatusPanelElements
{
    public sealed class TeamOutputRow
    {
        public string Name, Color;
        public bool Known;
        public double Damage;
    }

    public static class TeamOutput
    {
        public static string SafeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "队友";
            name = name.Replace('<', '＜').Replace('>', '＞').Replace('\n', ' ').Replace('\r', ' ').Trim();
            var elements = StringInfo.GetTextElementEnumerator(name);
            StringBuilder text = new StringBuilder();
            int count = 0;
            while (elements.MoveNext())
            {
                if (++count > 6) { text.Append('…'); break; }
                text.Append(elements.GetTextElement());
            }
            return text.ToString();
        }

        public static string Build(IList<TeamOutputRow> rows, double seconds, string note)
        {
            StringBuilder text = new StringBuilder("<color=#78dce8><b>队伍输出</b></color>");
            if (!string.IsNullOrEmpty(note)) text.Append(" <size=75%><color=#9aa0a6>").Append(note).Append("</color></size>");
            text.Append("\n<size=75%><color=#9aa0a6>玩家 · 总伤 · 平均DPS · 占比</color></size>");
            double total = 0;
            bool complete = rows != null && rows.Count > 0;
            if (rows != null) foreach (var row in rows)
            {
                if (!Valid(row)) complete = false;
                else total += row.Damage;
            }
            if (rows == null || rows.Count == 0) text.Append("\n<size=85%>等待玩家数据</size>");
            else foreach (var row in rows)
            {
                if (row == null) { text.Append("\n<size=85%>队友  等待同步</size>"); continue; }
                string color = row.Color;
                if (string.IsNullOrEmpty(color) || color.Length != 6) color = "ffffff";
                text.Append("\n<size=85%><color=#").Append(color).Append('>').Append(SafeName(row.Name)).Append("</color>  ");
                if (!Valid(row)) text.Append("<color=#9aa0a6>等待同步</color>");
                else
                {
                    text.Append(ElementTotals.Number(row.Damage)).Append("  DPS ")
                        .Append(ElementTotals.Number(seconds > 0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds) ? row.Damage / seconds : 0));
                    text.Append("  ").Append(complete ? ElementTotals.Number(total > 0 ? row.Damage / total * 100 : 0) + "%" : "—");
                }
                text.Append("</size>");
            }
            return text.ToString();
        }

        static bool Valid(TeamOutputRow row)
        { return row != null && row.Known && row.Damage >= 0 && !double.IsNaN(row.Damage) && !double.IsInfinity(row.Damage); }
    }
}
