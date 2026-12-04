using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Drop this on an empty GameObject in a URP scene (or let bootstrap create it).
    /// Connects to the Neuralis Node server and drives town / residents / HUD.
    /// </summary>
    public class AppBootstrap : MonoBehaviour
    {
        [SerializeField] string websocketUrl = "ws://127.0.0.1:8787/ws";
        [SerializeField] TownBuilder town;
        [SerializeField] ResidentView residents;
        [SerializeField] IsoRtsCamera iso;
        [SerializeField] DayNightController clock;
        [SerializeField] TownHud hud;
        [SerializeField] TownSocket socket;

        WorldSnapshot _world;
        string _lastChatId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (FindFirstObjectByType<AppBootstrap>() != null) return;
            var go = new GameObject("Neuralis");
            go.AddComponent<AppBootstrap>();
        }

        void Awake()
        {
            if (iso == null) iso = gameObject.AddComponent<IsoRtsCamera>();
            if (town == null) town = gameObject.AddComponent<TownBuilder>();
            if (residents == null) residents = gameObject.AddComponent<ResidentView>();
            if (clock == null) clock = gameObject.AddComponent<DayNightController>();
            if (hud == null) hud = gameObject.AddComponent<TownHud>();
            if (socket == null) socket = gameObject.AddComponent<TownSocket>();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.4f;

            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.None;

            var cam = iso.Cam != null ? iso.Cam.GetComponent<Camera>() : Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.allowHDR = true;
                cam.allowMSAA = true;
            }

            clock.Bind(sun, moon, cam);
            hud.Build();
            socket.Url = websocketUrl;
            socket.Status += hud.SetStatus;
            socket.Snapshot += OnSnapshot;
            socket.Connect();
        }

        void OnSnapshot(WorldSnapshot world)
        {
            _world = world;
            town.EnsureWorld(world);
            residents.Sync(world, iso.Cam != null ? iso.Cam.GetComponent<Camera>() : Camera.main);
            clock.Apply(world.timeOfDay);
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
    }
}
