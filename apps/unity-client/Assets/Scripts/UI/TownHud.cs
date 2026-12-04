using UnityEngine;
using UnityEngine.UI;

namespace Neuralis
{
    public class TownHud : MonoBehaviour
    {
        Text _clock;
        Text _phase;
        Text _pop;
        Text _lots;
        Text _day;
        Text _status;
        Text _comms;

        public void Build(Camera cam = null)
        {
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            if (cam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1.2f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            canvas.sortingOrder = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);

            var bar = Strip(canvasGo.transform, "TopBar", new Vector2(0, -8), new Vector2(1400, 56), new Color(1f, 0.97f, 0.93f, 0.94f));
            _day = Label(bar, "Day", "DAY  1", 80);
            _clock = Label(bar, "Clock", "08:00", 220);
            _phase = Label(bar, "Phase", "Morning", 400);
            _pop = Label(bar, "Pop", "POP  0", 620);
            _lots = Label(bar, "Lots", "LOTS  12", 780);
            _status = Label(bar, "Status", "Connecting…", 1100);

            var comms = Strip(canvasGo.transform, "Comms", new Vector2(16, 96), new Vector2(720, 36), new Color(1f, 0.97f, 0.93f, 0.0f));
            comms.GetComponent<Image>().enabled = false;
            var c = Label(comms, "Line", "COMMS", 0);
            c.alignment = TextAnchor.MiddleLeft;
            c.fontSize = 16;
            c.color = new Color(0.35f, 0.32f, 0.42f);
            _comms = c;
        }

        public void SetStatus(string s)
        {
            if (_status != null) _status.text = string.IsNullOrEmpty(s) ? "Live" : s;
        }

        public void Apply(WorldSnapshot world, string phase)
        {
            if (world == null) return;
            var minutes = Mathf.FloorToInt(world.timeOfDay);
            var h = Mathf.FloorToInt((minutes % 1440 + 1440) % 1440 / 60f);
            var m = ((minutes % 1440) + 1440) % 1440 % 60;
            if (_clock != null) _clock.text = $"{h:00}:{m:00}";
            if (_day != null) _day.text = $"DAY  {world.day}";
            if (_phase != null) _phase.text = phase;
            var awake = 0;
            if (world.residents != null)
            {
                foreach (var r in world.residents)
                {
                    if (r != null && r.activity != "sleeping" && string.IsNullOrEmpty(r.insidePlaceId)) awake++;
                }
            }
            if (_pop != null) _pop.text = $"POP  {awake}";
            if (_lots != null) _lots.text = $"LOTS  {world.places?.Length ?? 0}";
            if (_comms != null && world.chats != null && world.chats.Length > 0)
            {
                var last = world.chats[world.chats.Length - 1];
                _comms.text = $"COMMS {last.name}: {last.text}";
            }
        }

        static RectTransform Strip(Transform parent, string name, Vector2 anchored, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchored;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }

        static Text Label(Transform parent, string name, string value, float x)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(160f, 0f);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 18;
            t.color = new Color(0.22f, 0.38f, 0.32f);
            t.alignment = TextAnchor.MiddleLeft;
            t.text = value;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
    }
}
