using UnityEngine;

namespace Labyrinthe.Core
{
    /// <summary>Mise en forme des temps pour l'interface : « mm:ss.cc ».</summary>
    public static class TimeFormatter
    {
        public const string Empty = "--:--.--";

        public static string Format(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
                return Empty;

            // On travaille en centièmes entiers pour éviter les arrondis du type 59.999 → « 00:60.00 ».
            int totalHundredths = Mathf.FloorToInt(seconds * 100f);
            int minutes = totalHundredths / 6000;
            int secs = (totalHundredths / 100) % 60;
            int hundredths = totalHundredths % 100;
            return $"{minutes:00}:{secs:00}.{hundredths:00}";
        }

        public static string FormatOrEmpty(bool hasValue, float seconds)
        {
            return hasValue ? Format(seconds) : Empty;
        }
    }
}
