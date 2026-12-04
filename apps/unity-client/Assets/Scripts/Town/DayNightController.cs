using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.03f, 0.04f, 0.1f), new Color(0.58f, 0.74f, 1f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.04f, 0.045f, 0.08f), new Color(0.98f, 0.88f, 0.7f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.02f, 0.02f, 0.03f), new Color(0.5f, 0.44f, 0.34f), dayFactor);
            RenderSettings.fog = true;
            RenderSettings.fogColor = night
                ? new Color(0.08f, 0.1f, 0.18f)
                : Color.Lerp(sky, new Color(0.82f, 0.9f, 0.98f), 0.35f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = night ? 28f : 85f;
            RenderSettings.fogEndDistance = night ? 95f : 220f;
            var skybox = RenderSettings.skybox;
            if (skybox != null && skybox.HasProperty("_Exposure"))
                skybox.SetFloat("_Exposure", night ? 0.1f : 1.38f);
            if (skybox != null && skybox.HasProperty("_AtmosphereThickness"))
                skybox.SetFloat("_AtmosphereThickness", night ? 0.28f : 0.48f);
            if (skybox != null && skybox.HasProperty("_SkyTint"))
                skybox.SetColor("_SkyTint", night ? new Color(0.08f, 0.12f, 0.28f) : new Color(0.2f, 0.42f, 0.95f));

            var volume = FindFirstObjectByType<Volume>();
            if (volume != null && volume.sharedProfile != null && volume.sharedProfile.TryGet<ColorAdjustments>(out var colorAdj))
            {
                colorAdj.postExposure.Override(night ? -0.85f : 0.12f);
                colorAdj.contrast.Override(night ? 18f : 12f);
                colorAdj.saturation.Override(night ? 8f : 28f);
            }

            if (sun != null)
            {
                sun.intensity = night ? 0.015f : Mathf.Max(1.55f, sunIntensity.Evaluate(dayFactor) * 1.25f);
                sun.color = h < 8f || h > 17f ? new Color(1f, 0.7f, 0.45f) : new Color(1f, 0.96f, 0.86f);
                sun.shadowStrength = night ? 0.2f : 0.82f;
                var az = (h / 24f) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                var elev = h < 6.5f || h > 19.5f ? -4f : 12f + dayFactor * 16f;
                var r = 78f;
                sun.transform.position = new Vector3(38f + Mathf.Cos(az) * r, 12f + Mathf.Sin(elev * Mathf.Deg2Rad) * 58f, 38f + Mathf.Sin(az) * r);
                sun.transform.LookAt(new Vector3(38f, 0f, 38f));
            }

            if (moon != null)
            {
                moon.intensity = night ? 0.16f : 0.04f;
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
