using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Neuralis
{
    /// <summary>
    /// Drop this on an empty GameObject in a URP scene (or let bootstrap create it).
    /// Connects to the Neuralis Node server and drives town / residents / HUD.
    /// </summary>
    public class AppBootstrap : MonoBehaviour
    {
        [SerializeField] string websocketUrl = "ws://127.0.0.1:8787/ws";
        [SerializeField] string httpSnapshotUrl = "http://127.0.0.1:8787/api/v1/world";
        [SerializeField] TownBuilder town;
        [SerializeField] ResidentView residents;
        [SerializeField] IsoRtsCamera iso;
        [SerializeField] DayNightController clock;
        [SerializeField] TownHud hud;
        [SerializeField] TownSocket socket;

        WorldSnapshot _world;
        string _lastChatId;

        public WorldSnapshot World => _world;
        public IsoRtsCamera Iso => iso;
        public TownBuilder Town => town;
        public DayNightController Clock => clock;
        public string HttpSnapshotUrl => httpSnapshotUrl;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindFirstObjectByType<AppBootstrap>() != null) return;
            var go = new GameObject("Neuralis");
            go.AddComponent<AppBootstrap>();
        }

        bool _inited;

        void Awake()
        {
            EnsureInit();
            socket.Url = websocketUrl;
            socket.Status += hud.SetStatus;
            socket.Snapshot += OnSnapshot;
            socket.Connect();
        }

        public void EnsureInit()
        {
            if (_inited) return;
            _inited = true;
            if (iso == null) iso = gameObject.AddComponent<IsoRtsCamera>();
            iso.EnsureCamera();
            if (town == null) town = gameObject.AddComponent<TownBuilder>();
            if (residents == null) residents = gameObject.AddComponent<ResidentView>();
            if (clock == null) clock = gameObject.AddComponent<DayNightController>();
            if (hud == null) hud = gameObject.AddComponent<TownHud>();
            if (socket == null) socket = gameObject.AddComponent<TownSocket>();

            ApplySky();
            if (FindFirstObjectByType<Volume>() == null) AddPostVolume();

            var sun = GameObject.Find("Sun")?.GetComponent<Light>();
            if (sun == null)
            {
                var sunGo = new GameObject("Sun");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.78f;
                sun.shadowBias = 0.04f;
                sun.shadowNormalBias = 0.4f;
            }

            var moon = GameObject.Find("Moon")?.GetComponent<Light>();
            if (moon == null)
            {
                var moonGo = new GameObject("Moon");
                moon = moonGo.AddComponent<Light>();
                moon.type = LightType.Directional;
                moon.shadows = LightShadows.None;
            }

            var cam = iso.Cam != null ? iso.Cam.GetComponent<Camera>() : Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;
                cam.allowMSAA = true;
                cam.backgroundColor = new Color(0.38f, 0.66f, 0.90f);
            }

            clock.Bind(sun, moon, cam);
            if (FindFirstObjectByType<Canvas>() == null) hud.Build();

            if (iso.Cam != null)
            {
                foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                {
                    if (c != null && c.gameObject != iso.Cam.gameObject) c.enabled = false;
                }
            }
        }

        public void OnSnapshot(WorldSnapshot world)
        {
            _world = world;
            town.EnsureWorld(world);
            residents.Sync(world, iso.Cam != null ? iso.Cam.GetComponent<Camera>() : Camera.main);
            clock.Apply(world.timeOfDay);
            town.SetNightWindows(clock.Phase == "Night" || clock.Phase == "Dusk");
            hud.Apply(world, clock.Phase);
            if (world.chats != null && world.chats.Length > 0)
            {
                var last = world.chats[world.chats.Length - 1];
                if (last.id != _lastChatId)
                {
                    _lastChatId = last.id;
                    residents.ShowSpeech(last.residentId, last.text);
                }
            }
        }

        public void ApplyOffline(WorldSnapshot world)
        {
            OnSnapshot(world);
        }

        void ApplySky()
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return;
            var sky = new Material(skyShader);
            sky.SetFloat("_SunSize", 0.04f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 0.48f);
            sky.SetColor("_SkyTint", new Color(0.2f, 0.42f, 0.95f));
            sky.SetColor("_GroundColor", new Color(0.42f, 0.5f, 0.36f));
            sky.SetFloat("_Exposure", 1.38f);
            RenderSettings.skybox = sky;
            RenderSettings.sun = GameObject.Find("Sun")?.GetComponent<Light>();
        }

        void AddPostVolume()
        {
            var go = new GameObject("PostVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.7f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(26f);
            color.contrast.Override(10f);
            color.postExposure.Override(0.12f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(10f);
            wb.tint.Override(3f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.08f);
            volume.sharedProfile = profile;
        }
    }
}
