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
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.10f, 0.16f, 0.38f), new Color(0.78f, 0.88f, 1.0f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.08f, 0.10f, 0.18f), new Color(0.90f, 0.88f, 0.82f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.05f, 0.05f, 0.07f), new Color(0.62f, 0.60f, 0.55f), dayFactor);
            RenderSettings.fog = true;
            RenderSettings.fogColor = night
                ? new Color(0.06f, 0.10f, 0.24f)
                : new Color(0.82f, 0.90f, 0.97f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = night ? 45f : 180f;
            RenderSettings.fogEndDistance = night ? 140f : 360f;
            var skybox = RenderSettings.skybox;
            if (skybox != null && skybox.HasProperty("_Top"))
            {
                skybox.SetColor("_Top", night ? new Color(0.05f, 0.08f, 0.22f) : new Color(0.28f, 0.55f, 0.90f));
                skybox.SetColor("_Horizon", night ? new Color(0.10f, 0.16f, 0.38f) : new Color(0.58f, 0.78f, 0.95f));
                skybox.SetFloat("_Exposure", night ? 0.9f : 1.0f);
            }
            if (skybox != null && skybox.HasProperty("_AtmosphereThickness"))
                skybox.SetFloat("_AtmosphereThickness", night ? 0.45f : 1.0f);
            if (skybox != null && skybox.HasProperty("_SkyTint"))
                skybox.SetColor("_SkyTint", night ? new Color(0.12f, 0.22f, 0.55f) : new Color(0.55f, 0.72f, 0.95f));
            if (skybox != null && skybox.HasProperty("_Exposure") && !skybox.HasProperty("_Top"))
                skybox.SetFloat("_Exposure", night ? 0.35f : 1.25f);

            foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (volume.sharedProfile == null || !volume.sharedProfile.TryGet<ColorAdjustments>(out var colorAdj)) continue;
                colorAdj.postExposure.Override(night ? -0.55f : 0.08f);
                colorAdj.contrast.Override(night ? 18f : 8f);
                colorAdj.saturation.Override(night ? 10f : 8f);
                colorAdj.colorFilter.Override(night ? new Color(0.72f, 0.8f, 1f) : Color.white);
            }

            if (sun != null)
            {
                sun.intensity = night ? 0f : 1.7f;
                sun.color = night ? Color.black : new Color(1f, 0.93f, 0.82f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = night ? 0f : 0.78f;
                sun.shadowBias = 0.02f;
                sun.shadowNormalBias = 0.12f;
                // Cinematic low sun from camera-right so plaza shadows run long across the cobble.
                sun.transform.position = new Vector3(68f, 40f, 14f);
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
