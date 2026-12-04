using System;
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
        [SerializeField] VillageUi villageUi;

        WorldSnapshot _world;
        string _lastChatId;

        public WorldSnapshot World => _world;
        public IsoRtsCamera Iso => iso;
        public TownBuilder Town => town;
        public DayNightController Clock => clock;
        public VillageUi VillageUi => villageUi;
        public TownHud Hud => hud;
        public ResidentView Residents => residents;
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
            var savedWs = PlayerPrefs.GetString("neuralis.ws", "");
            var savedHttp = PlayerPrefs.GetString("neuralis.http", "");
            websocketUrl = OriginUrls.ResolveWs(savedHttp, savedWs);
            var httpBase = OriginUrls.ResolveHttp(savedHttp);
            httpSnapshotUrl = string.IsNullOrEmpty(httpBase) ? "/api/v1/world" : httpBase + "/api/v1/world";
            socket.Url = websocketUrl;
            socket.Status += hud.SetStatus;
            socket.Snapshot += OnSnapshot;
            socket.ChatMessage += (conv, msg) => villageUi?.OnChatPush(conv, msg);
            socket.Typing += (id, on, status) => villageUi?.OnTyping(id, on, status);
            socket.BotUpsert += bot => villageUi?.OnBotUpsert(bot);
            socket.BotRemoved += id => villageUi?.OnBotRemoved(id);
            socket.RosterSync += at => villageUi?.SetLastSync(at);
            socket.Connect();
            villageUi?.RefreshBots();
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
            if (villageUi == null) villageUi = gameObject.AddComponent<VillageUi>();

            ApplySky();
            AddPostVolume();

            var sun = GameObject.Find("Sun")?.GetComponent<Light>();
            if (sun == null)
            {
                var sunGo = new GameObject("Sun");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.92f;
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
            if (FindFirstObjectByType<Canvas>() == null) hud.Build(cam);
            villageUi.Town = town;
            villageUi.Bind(residents, iso);
            villageUi.Build(cam);
            villageUi.SetWorldCamera(cam);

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
            try
            {
                clock.Apply(world.timeOfDay, world.sunrise, world.sunset);
            }
            catch (Exception e)
            {
                Debug.LogError("clock.Apply failed: " + e);
            }
            try
            {
                hud.Apply(world, clock != null ? clock.Phase : "");
            }
            catch (Exception e)
            {
                Debug.LogError("hud.Apply failed: " + e);
            }
            try
            {
                town.EnsureWorld(world);
            }
            catch (Exception e)
            {
                Debug.LogError("town.EnsureWorld failed: " + e);
            }
            try
            {
                residents.Sync(world, iso.Cam != null ? iso.Cam.GetComponent<Camera>() : Camera.main);
            }
            catch (Exception e)
            {
                Debug.LogError("residents.Sync failed: " + e);
            }
            try
            {
                town.SetNightWindows(clock != null && (clock.Phase == "Night" || clock.Phase == "Dusk"));
            }
            catch (Exception e)
            {
                Debug.LogError("town.SetNightWindows failed: " + e);
            }
            try
            {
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
            catch (Exception e)
            {
                Debug.LogError("chat speech failed: " + e);
            }
        }

        public void ApplyOffline(WorldSnapshot world)
        {
            OnSnapshot(world);
            hud?.SetStatus("Live");
        }

        void ApplySky()
        {
            var skyShader = ShaderLib.Sky;
            if (skyShader == null)
            {
                Debug.LogError("Neuralis: sky shader missing");
                return;
            }
            var sky = ShaderLib.Create(skyShader, Color.white);
            if (sky == null) return;
            if (sky.HasProperty("_Top"))
            {
                sky.SetColor("_Top", new Color(0.32f, 0.58f, 0.92f));
                sky.SetColor("_Horizon", new Color(0.62f, 0.80f, 0.96f));
                sky.SetColor("_Ground", new Color(0.55f, 0.70f, 0.48f));
                sky.SetColor("_Cloud", new Color(0.98f, 0.99f, 1f));
                sky.SetFloat("_Exposure", 1.05f);
                sky.SetFloat("_Night", 0f);
            }
            else
            {
                sky.SetFloat("_SunSize", 0.04f);
                sky.SetFloat("_AtmosphereThickness", 1.0f);
                sky.SetColor("_SkyTint", new Color(0.55f, 0.72f, 0.95f));
                sky.SetColor("_GroundColor", new Color(0.5f, 0.62f, 0.42f));
                sky.SetFloat("_Exposure", 1.25f);
            }
            RenderSettings.skybox = sky;
            RenderSettings.sun = GameObject.Find("Sun")?.GetComponent<Light>();
        }

        void AddPostVolume()
        {
            var go = new GameObject("PostVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.16f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.45f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(8f);
            color.contrast.Override(8f);
            color.postExposure.Override(0.08f);
            color.colorFilter.Override(Color.white);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(0f);
            wb.tint.Override(0f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.12f);
            volume.sharedProfile = profile;
        }
    }
}
