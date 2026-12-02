using System;
using System.Globalization;

namespace MurimRise.Core.Formulas
{
    /// <summary>
    /// Clean K/M/B number formatter for mobile portrait HUD (Master Plan Section 10 & M2 Spec).
    /// </summary>
    public static class NumberFormatter
    {
        public static string Format(double value)
        {
            double abs = Math.Abs(value);
            string sign = value < 0 ? "-" : string.Empty;

            if (abs >= 1_000_000_000.0)
                return sign + (abs / 1_000_000_000.0).ToString("0.##", CultureInfo.InvariantCulture) + "B";
            if (abs >= 1_000_000.0)
                return sign + (abs / 1_000_000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M";
            if (abs >= 10_000.0)
                return sign + (abs / 1_000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            if (abs >= 1_000.0)
                return sign + (abs / 1_000.0).ToString("0.##", CultureInfo.InvariantCulture) + "K";

            return sign + Math.Round(abs, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
