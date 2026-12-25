using System.Globalization;

namespace ArmorRush.UI
{
    public static class UIText
    {
        /// <summary>1250 -> "1 250", as in the design.</summary>
        public static string Number(int value) => value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

        /// <summary>"08:12:40", the hours go over 24.</summary>
        public static string Clock(int seconds) => $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";

        /// <summary>"2d 14h", in the last day "08:12:40".</summary>
        public static string Days(int seconds) =>
            seconds >= 86400 ? $"{seconds / 86400}d {seconds / 3600 % 24}h" : Clock(seconds);
    }
}
