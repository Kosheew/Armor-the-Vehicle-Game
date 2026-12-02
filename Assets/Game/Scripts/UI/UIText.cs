using System.Globalization;

namespace ArmorRush.UI
{
    public static class UIText
    {
        /// <summary>1250 -> "1 250", as in the design.</summary>
        public static string Number(int value) => value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');
    }
}
