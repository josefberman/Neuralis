using UnityEngine;

namespace Neuralis
{
    /// <summary>Approximate sunrise/sunset for Rosh Haayin (32.1N, 34.96E).</summary>
    public static class Solar
    {
        public static float Sunrise(float lat, float lon) => Times(lat, lon).x;
        public static float Sunset(float lat, float lon) => Times(lat, lon).y;

        public static Vector2 Times(float lat, float lon)
        {
            var now = System.DateTime.UtcNow;
            var n = now.DayOfYear;
            var decl = 23.44f * Mathf.Sin((2f * Mathf.PI / 365f) * (n - 81));
            var latR = lat * Mathf.Deg2Rad;
            var declR = decl * Mathf.Deg2Rad;
            var cosHa = Mathf.Clamp(-Mathf.Tan(latR) * Mathf.Tan(declR), -1f, 1f);
            var haHours = Mathf.Acos(cosHa) * Mathf.Rad2Deg / 15f;
            var tz = 2f;
            var solarNoon = 12f - lon / 15f + tz;
            return new Vector2((solarNoon - haHours) * 60f, (solarNoon + haHours) * 60f);
        }
    }
}
