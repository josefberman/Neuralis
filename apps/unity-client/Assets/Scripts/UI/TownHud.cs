using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Neuralis
{
    public class TownHud : MonoBehaviour
    {
        TMP_Text _clock;
        TMP_Text _phase;
        TMP_Text _pop;
        TMP_Text _lots;
        TMP_Text _day;
        TMP_Text _status;
        TMP_Text _comms;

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
            VillageChrome.ApplyScaler(canvasGo.GetComponent<CanvasScaler>());

            var bar = Strip(canvasGo.transform, "TopBar", new Color(1f, 0.97f, 0.93f, 0.94f));
            _day = Label(bar, "Date", "—", 72);
            _clock = Label(bar, "Clock", "08:00", 64);
            _phase = Label(bar, "Phase", "Morning", 72);
            _pop = Label(bar, "Pop", "POP  0", 72);
            _lots = Label(bar, "Lots", "LOTS  12", 80);
            _status = Label(bar, "Status", "Connecting…", 88);

            var commsGo = new GameObject("Comms", typeof(RectTransform), typeof(TextMeshProUGUI));
            commsGo.transform.SetParent(canvasGo.transform, false);
            var commsRt = commsGo.GetComponent<RectTransform>();
            commsRt.anchorMin = new Vector2(0f, 1f);
            commsRt.anchorMax = new Vector2(1f, 1f);
            commsRt.pivot = new Vector2(0f, 1f);
            commsRt.offsetMin = new Vector2(16f, -92f);
            commsRt.offsetMax = new Vector2(-16f, -58f);
            var c = commsGo.GetComponent<TextMeshProUGUI>();
            var commsFont = VillageChrome.TmpFont();
            if (commsFont != null) c.font = commsFont;
            c.fontSize = 16;
            c.enableAutoSizing = false;
            c.alignment = TextAlignmentOptions.MidlineLeft;
            c.color = new Color(0.35f, 0.32f, 0.42f);
            c.text = "COMMS";
            c.overflowMode = TextOverflowModes.Overflow;
            c.raycastTarget = false;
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
            var wrapped = (minutes % 1440 + 1440) % 1440;
            var h = wrapped / 60;
            var m = wrapped % 60;
            if (_clock != null) _clock.text = $"{h:00}:{m:00}";
            if (_day != null) _day.text = FormatDate(world.date);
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

        static string FormatDate(string iso)
        {
            if (string.IsNullOrEmpty(iso) || iso.Length < 10) return iso ?? "";
            var months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            if (!int.TryParse(iso.Substring(5, 2), out var month) || month < 1 || month > 12) return iso;
            if (!int.TryParse(iso.Substring(8, 2), out var day)) return iso;
            return $"{day} {months[month - 1]}";
        }

        static RectTransform Strip(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(12f, -56f);
            rt.offsetMax = new Vector2(-12f, -8f);
            go.GetComponent<Image>().color = color;
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 6, 6);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            return rt;
        }

        static TMP_Text Label(Transform parent, string name, string value, float minWidth)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minWidth = minWidth;
            le.preferredWidth = minWidth;
            le.flexibleWidth = name == "Status" ? 1f : 0f;
            var t = go.GetComponent<TextMeshProUGUI>();
            var font = VillageChrome.TmpFont();
            if (font != null) t.font = font;
            t.fontSize = 20;
            t.enableAutoSizing = false;
            t.color = new Color(0.22f, 0.38f, 0.32f);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = value;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableWordWrapping = false;
            t.raycastTarget = false;
            t.extraPadding = true;
            return t;
        }
    }
}
