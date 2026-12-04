using UnityEngine;
using UnityEngine.Rendering;

namespace Neuralis
{
    public class DayNightController : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Light moon;
        [SerializeField] Camera skyCamera;
        [SerializeField] AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1.55f);

        public string Phase { get; private set; } = "Morning";
        public Light Sun => sun;

        public void Bind(Light sunLight, Light moonLight, Camera cam)
        {
            sun = sunLight;
            moon = moonLight;
            skyCamera = cam;
        }

        public void Apply(float timeOfDayMinutes)
        {
            var wrapped = ((timeOfDayMinutes % 1440f) + 1440f) % 1440f;
            var h = wrapped / 60f;
            var dayFactor = Mathf.Clamp01(Mathf.Sin(((h - 5.5f) / 13.5f) * Mathf.PI));
            var night = h < 6f || h >= 20f;

            Phase = h < 5f ? "Night" : h < 7f ? "Dawn" : h < 12f ? "Morning" : h < 17f ? "Afternoon" : h < 20f ? "Dusk" : "Night";

            var sky = SkyColor(h);
            if (skyCamera != null && skyCamera.clearFlags == CameraClearFlags.SolidColor)
                skyCamera.backgroundColor = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.12f, 0.16f, 0.28f), new Color(0.72f, 0.84f, 1f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.08f, 0.1f, 0.16f), new Color(0.92f, 0.82f, 0.64f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.05f, 0.07f, 0.05f), new Color(0.42f, 0.38f, 0.28f), dayFactor);
            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.Lerp(sky, new Color(0.85f, 0.88f, 0.92f), 0.35f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 110f;
            RenderSettings.fogEndDistance = 260f;

            if (sun != null)
            {
                sun.intensity = sunIntensity.Evaluate(dayFactor);
                sun.color = h < 8f || h > 17f ? new Color(1f, 0.72f, 0.48f) : new Color(1f, 0.94f, 0.82f);
                var az = (h / 24f) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                var elev = h < 6.5f || h > 19.5f ? -4f : 18f + dayFactor * 22f;
                var r = 78f;
                sun.transform.position = new Vector3(38f + Mathf.Cos(az) * r, 12f + Mathf.Sin(elev * Mathf.Deg2Rad) * 58f, 38f + Mathf.Sin(az) * r);
                sun.transform.LookAt(new Vector3(38f, 0f, 38f));
            }

            if (moon != null)
            {
                moon.intensity = night ? 0.38f : 0.05f;
                moon.color = new Color(0.72f, 0.78f, 1f);
                moon.transform.position = new Vector3(10f, 40f, -20f);
                moon.transform.LookAt(new Vector3(38f, 0f, 38f));
            }
        }

        static Color SkyColor(float h)
        {
            var night = new Color(0.11f, 0.16f, 0.29f);
            var dawn = new Color(0.94f, 0.71f, 0.54f);
            var day = new Color(0.42f, 0.68f, 0.92f);
            var dusk = new Color(0.91f, 0.66f, 0.47f);
            if (h < 5f) return night;
            if (h < 7f) return Color.Lerp(night, dawn, (h - 5f) / 2f);
            if (h < 8f) return Color.Lerp(dawn, day, h - 7f);
            if (h < 17f) return day;
            if (h < 19f) return Color.Lerp(day, dusk, (h - 17f) / 2f);
            if (h < 21f) return Color.Lerp(dusk, night, (h - 19f) / 2f);
            return night;
        }
    }
}
