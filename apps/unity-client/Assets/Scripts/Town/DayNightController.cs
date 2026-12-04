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
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.12f, 0.28f), new Color(0.42f, 0.56f, 0.82f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.05f, 0.06f, 0.1f), new Color(0.62f, 0.55f, 0.48f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.04f, 0.04f, 0.05f), new Color(0.32f, 0.3f, 0.26f), dayFactor);
            RenderSettings.fog = true;
            RenderSettings.fogColor = night
                ? new Color(0.05f, 0.09f, 0.22f)
                : new Color(0.72f, 0.82f, 0.94f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = night ? 40f : 95f;
            RenderSettings.fogEndDistance = night ? 130f : 240f;
            var skybox = RenderSettings.skybox;
            if (skybox != null && skybox.HasProperty("_Exposure"))
                skybox.SetFloat("_Exposure", night ? 0.48f : 1.35f);
            if (skybox != null && skybox.HasProperty("_AtmosphereThickness"))
                skybox.SetFloat("_AtmosphereThickness", night ? 0.28f : 0.16f);
            if (skybox != null && skybox.HasProperty("_SkyTint"))
                skybox.SetColor("_SkyTint", night ? new Color(0.12f, 0.22f, 0.55f) : new Color(0.42f, 0.62f, 0.95f));

            foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (volume.sharedProfile == null || !volume.sharedProfile.TryGet<ColorAdjustments>(out var colorAdj)) continue;
                colorAdj.postExposure.Override(night ? -0.85f : -0.32f);
                colorAdj.contrast.Override(night ? 22f : 18f);
                colorAdj.saturation.Override(night ? 12f : 16f);
                colorAdj.colorFilter.Override(night ? new Color(0.72f, 0.8f, 1f) : new Color(1f, 0.96f, 0.9f));
            }

            if (sun != null)
            {
                sun.intensity = night ? 0f : 2.05f;
                sun.color = night ? Color.black : new Color(1f, 0.93f, 0.82f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = night ? 0f : 0.92f;
                sun.shadowBias = 0.03f;
                sun.shadowNormalBias = 0.35f;
                // Cinematic low sun from camera-right so plaza shadows run long across the cobble.
                sun.transform.position = new Vector3(78f, 26f, 8f);
                sun.transform.LookAt(new Vector3(38f, 0.4f, 42f));
            }

            if (moon != null)
            {
                moon.intensity = night ? 1.15f : 0.02f;
                moon.color = new Color(0.42f, 0.58f, 0.95f);
                moon.shadows = night ? LightShadows.Soft : LightShadows.None;
                moon.shadowStrength = 0.45f;
                moon.transform.position = new Vector3(12f, 48f, -24f);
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
