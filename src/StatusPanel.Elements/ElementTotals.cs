using System;
using System.Globalization;

namespace StatusPanelElements
{
    // Pure accounting: one hit belongs to exactly one (possibly combined) element.
    public sealed class ElementTotals
    {
        readonly double[] totals = new double[21];
        public void Reset() { Array.Clear(totals, 0, totals.Length); }
        public void Add(int element, double amount)
        {
            if (element < 0 || element >= totals.Length || amount <= 0 || double.IsNaN(amount) || double.IsInfinity(amount)) return;
            totals[element] += amount;
        }
        public double Total(int element) { return totals[element]; }
        public double Dps(int element, double seconds) { return seconds > 0 ? totals[element] / seconds : 0; }
        public static double Bonus(double current, double baseline)
        {
            if (baseline <= 0 || double.IsNaN(current) || double.IsInfinity(current)) return double.NaN;
            return (current / baseline - 1) * 100;
        }
        public static string Number(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n)) return "—";
            if (Math.Abs(n) >= 100000000) return (n / 100000000).ToString("0.##", CultureInfo.InvariantCulture) + "亿";
            if (Math.Abs(n) >= 10000) return (n / 10000).ToString("0.##", CultureInfo.InvariantCulture) + "万";
            return n.ToString(Math.Abs(n) >= 100 ? "0" : "0.#", CultureInfo.InvariantCulture);
        }
        public static string Percent(double n)
        {
            if (double.IsNaN(n) || double.IsInfinity(n)) return "—";
            if (Math.Abs(n) < 0.05) n = 0;
            return (n >= 0 ? "+" : "") + n.ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }
    }
}
