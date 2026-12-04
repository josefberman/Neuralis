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

        public void Apply(float timeOfDayMinutes, float sunriseMinutes = -1f, float sunsetMinutes = -1f)
        {
            var wrapped = ((timeOfDayMinutes % 1440f) + 1440f) % 1440f;
            var h = wrapped / 60f;
            var rise = sunriseMinutes > 0f ? sunriseMinutes : Solar.Sunrise(32.1f, 34.96f);
            var set = sunsetMinutes > 0f ? sunsetMinutes : Solar.Sunset(32.1f, 34.96f);
            var night = wrapped < rise - 40f || wrapped >= set + 40f;
            var dawn = wrapped >= rise - 40f && wrapped < rise + 20f;
            var dusk = wrapped >= set - 20f && wrapped < set + 40f;
            var span = Mathf.Max(60f, set - rise);
            var u = Mathf.Clamp01((wrapped - rise) / span);
            var dayFactor = night ? 0f : Mathf.Clamp01(Mathf.Sin(u * Mathf.PI));

            Phase = night ? "Night" : dawn ? "Dawn" : dusk ? "Dusk" : h < 12f ? "Morning" : "Afternoon";

            var sky = SkyColorAt(wrapped, rise, set);
            if (skyCamera != null && skyCamera.clearFlags == CameraClearFlags.SolidColor)
                skyCamera.backgroundColor = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.05f, 0.07f, 0.16f), new Color(0.92f, 0.95f, 1.0f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.06f, 0.08f, 0.14f), new Color(0.96f, 0.93f, 0.86f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.02f, 0.03f, 0.05f), new Color(0.68f, 0.64f, 0.56f), dayFactor);
            RenderSettings.ambientIntensity = night ? 0.22f : 1f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = night
                ? new Color(0.03f, 0.05f, 0.10f)
                : new Color(0.82f, 0.90f, 0.97f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = night ? 70f : 180f;
            RenderSettings.fogEndDistance = night ? 200f : 360f;
            var skybox = RenderSettings.skybox;
            if (skybox != null && skybox.HasProperty("_Top"))
            {
                skybox.SetColor("_Top", night ? new Color(0.02f, 0.03f, 0.10f) : new Color(0.32f, 0.58f, 0.92f));
                skybox.SetColor("_Horizon", night ? new Color(0.06f, 0.09f, 0.18f) : new Color(0.62f, 0.80f, 0.96f));
                if (skybox.HasProperty("_Ground"))
                    skybox.SetColor("_Ground", night ? new Color(0.02f, 0.03f, 0.07f) : new Color(0.55f, 0.70f, 0.48f));
                skybox.SetFloat("_Exposure", night ? 0.55f : 1.05f);
                if (skybox.HasProperty("_Night")) skybox.SetFloat("_Night", night ? 1f : 0f);
                if (skybox.HasProperty("_Cloud")) skybox.SetColor("_Cloud", night ? new Color(0.18f, 0.22f, 0.32f) : new Color(0.98f, 0.99f, 1f));
            }
            if (skybox != null && skybox.HasProperty("_AtmosphereThickness"))
                skybox.SetFloat("_AtmosphereThickness", night ? 0.45f : 1.0f);
            if (skybox != null && skybox.HasProperty("_SkyTint"))
                skybox.SetColor("_SkyTint", night ? new Color(0.12f, 0.22f, 0.55f) : new Color(0.55f, 0.72f, 0.95f));
            if (skybox != null && skybox.HasProperty("_Exposure") && !skybox.HasProperty("_Top"))
                skybox.SetFloat("_Exposure", night ? 0.35f : 1.25f);

            foreach (var volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (volume.sharedProfile == null) continue;
                if (volume.sharedProfile.TryGet<ColorAdjustments>(out var colorAdj))
                {
                    colorAdj.postExposure.Override(night ? -1.15f : 0.08f);
                    colorAdj.contrast.Override(night ? 12f : 8f);
                    colorAdj.saturation.Override(night ? -6f : 8f);
                    colorAdj.colorFilter.Override(night ? new Color(0.62f, 0.72f, 1f) : Color.white);
                }
                if (volume.sharedProfile.TryGet<Bloom>(out var bloom))
                {
                    bloom.intensity.Override(night ? 0.28f : 0.16f);
                    bloom.threshold.Override(night ? 0.85f : 0.95f);
                    bloom.scatter.Override(0.45f);
                }
                if (volume.sharedProfile.TryGet<Tonemapping>(out var tone))
                    tone.mode.Override(night ? TonemappingMode.Neutral : TonemappingMode.ACES);
                if (volume.sharedProfile.TryGet<WhiteBalance>(out var wb))
                {
                    wb.temperature.Override(night ? -14f : 0f);
                    wb.tint.Override(night ? -6f : 0f);
                }
            }

            if (sun != null)
            {
                sun.intensity = Mathf.Lerp(0f, 1.7f, dayFactor);
                sun.color = Color.Lerp(new Color(1f, 0.55f, 0.32f), new Color(1f, 0.93f, 0.82f), dayFactor);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = Mathf.Lerp(0f, 0.78f, dayFactor);
                sun.shadowBias = 0.02f;
                sun.shadowNormalBias = 0.12f;
                var elev = dayFactor * 58f + 8f;
                var az = Mathf.Lerp(80f, 260f, u);
                var rad = 70f;
                var look = new Vector3(38f, 0.4f, 42f);
                sun.transform.position = look + Quaternion.Euler(0f, az, 0f) * new Vector3(0f, Mathf.Sin(elev * Mathf.Deg2Rad) * rad, -Mathf.Cos(elev * Mathf.Deg2Rad) * rad);
                sun.transform.LookAt(look);
            }

            if (moon != null)
            {
                moon.intensity = night ? 0.22f : 0.02f;
                moon.color = new Color(0.55f, 0.66f, 0.92f);
                moon.shadows = night ? LightShadows.Soft : LightShadows.None;
                moon.shadowStrength = 0.22f;
                moon.transform.position = new Vector3(12f, 48f, -24f);
                moon.transform.LookAt(new Vector3(38f, 0f, 38f));
            }
        }

        static Color SkyColorAt(float minutes, float rise, float set)
        {
            var nightC = new Color(0.03f, 0.05f, 0.12f);
            var dawnC = new Color(0.94f, 0.71f, 0.54f);
            var dayC = new Color(0.42f, 0.68f, 0.92f);
            var duskC = new Color(0.91f, 0.66f, 0.47f);
            if (minutes < rise - 40f) return nightC;
            if (minutes < rise) return Color.Lerp(nightC, dawnC, (minutes - (rise - 40f)) / 40f);
            if (minutes < rise + 20f) return Color.Lerp(dawnC, dayC, (minutes - rise) / 20f);
            if (minutes < set - 20f) return dayC;
            if (minutes < set) return Color.Lerp(dayC, duskC, (minutes - (set - 20f)) / 20f);
            if (minutes < set + 40f) return Color.Lerp(duskC, nightC, (minutes - set) / 40f);
            return nightC;
        }
    }
}
