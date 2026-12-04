using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Neuralis
{
    public class VillageUi : MonoBehaviour
    {
        static readonly string[] Models = { "Knight", "Barbarian", "Rogue", "Rogue_Hooded" };
        static readonly string[] Accents = { "#c4456a", "#4db8a6", "#c85e52", "#4a6280", "#2ebfb0", "#dc7a90" };

        public OwnerApi Api = OwnerApi.FromPrefs();
        public ResidentView Residents;
        public IsoRtsCamera Iso;
        public TownBuilder Town;

        [NonSerialized] List<PublicBot> _bots = new();
        [NonSerialized] Dictionary<string, int> _unread = new();
        [NonSerialized] List<ChatMessageDto> _history = new();
        [NonSerialized] List<GameObject> _rosterRows = new();
        [NonSerialized] List<GameObject> _bubbles = new();

        PublicBot _selected;
        string _ownerConversationId;
        string _typingStatus;
        bool _rosterOpen = true;
        bool _chatOpen;
        float _chatPoll;
        bool _shiftHeld;
        int _modelIndex;
        int _colorIndex;
        GameObject _previewGo;

        Canvas _canvas;
        RectTransform _roster;
        GameObject _rosterTab;
        RectTransform _chat;
        RectTransform _modal;
        RectTransform _rosterList;
        RectTransform _historyRt;
        ScrollRect _historyScroll;
        GameObject _historyPad;
        TMP_InputField _composer;
        TMP_Text _chatName;
        TMP_Text _chatTitle;
        Image _chatDot;
        GameObject _typingRow;
        TMP_Text _typingText;
        TMP_Text _statusHint;
        TMP_Text _syncNote;
        long _lastSyncAt;
        TMP_Text _previewLabel;
        Image _previewSwatch;
        RawImage _previewImage;
        Camera _previewCam;
        RenderTexture _previewRt;
        Button _modelBtn;
        Button _colorBtn;
        TMP_InputField _setUrl;
        TMP_InputField _setToken;
        GameObject _lookRoot;
        GameObject _settingsRoot;

        public IReadOnlyList<PublicBot> Bots => _bots;
        public PublicBot Selected => _selected;

        public void Bind(ResidentView residents, IsoRtsCamera iso)
        {
            Residents = residents;
            Iso = iso;
            if (Iso != null) Iso.WorldClicked += OnWorldRay;
        }

        void EnsureLists()
        {
            _bots ??= new List<PublicBot>();
            _unread ??= new Dictionary<string, int>();
            _history ??= new List<ChatMessageDto>();
            _rosterRows ??= new List<GameObject>();
            _bubbles ??= new List<GameObject>();
        }

        public void Build(Camera cam)
        {
            EnsureLists();
            if (_canvas != null) return;
            EnsureEventSystem();

            var root = new GameObject("VillageUi", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 1.05f;
            _canvas.sortingOrder = 20;
            VillageChrome.ApplyScaler(root.GetComponent<CanvasScaler>());

            BuildRoster(root.transform);
            BuildChat(root.transform);
            BuildModal(root.transform);
            _statusHint = VillageChrome.Label(root.transform, "Hint", "", 14, VillageChrome.Muted, TextAnchor.LowerLeft);
            VillageChrome.Anchor(_statusHint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 12), new Vector2(420, 36));
            CloseChat();
            HideModals();
            ApplyResponsiveLayout();
            if (_narrow) ShowRoster(false);
        }

        public void SetWorldCamera(Camera cam)
        {
            if (_canvas != null) _canvas.worldCamera = cam;
        }

        public void SetLastSync(long ms)
        {
            if (ms > 0) _lastSyncAt = ms;
            if (_syncNote == null) return;
            _syncNote.text = _lastSyncAt > 0
                ? "Synced from Grok Bot  ·  " + FormatTime(_lastSyncAt)
                : "Synced from Grok Bot";
        }

        public void ApplyBots(PublicBot[] bots, long syncedAt = 0)
        {
            EnsureLists();
            _bots.Clear();
            if (bots != null)
            {
                foreach (var b in bots)
                {
                    if (b == null || string.IsNullOrEmpty(b.id)) continue;
                    if (b.thinking) b.presence = "thinking";
                    else if (string.IsNullOrEmpty(b.presence)) b.presence = "online";
                    _bots.Add(b);
                }
            }
            RebuildRoster();
            if (_selected != null)
            {
                var still = _bots.Find(b => b.id == _selected.id);
                if (still != null)
                {
                    _selected = still;
                    PaintChatHeader();
                }
            }
            if (syncedAt > 0) SetLastSync(syncedAt);
        }

        public async void RefreshBots()
        {
            if (string.IsNullOrEmpty(Api?.OwnerToken))
            {
                Hint("Open Settings and paste the owner token.");
                return;
            }
            try
            {
                var json = await Api.Get("/api/v1/owner/bots");
                var wrap = OwnerJson.Bots(json);
                ApplyBots(wrap.bots, wrap.syncedAt);
                Hint("");
            }
            catch (Exception e)
            {
                Hint(NeedsToken(e) ? "Open Settings and paste the owner token." : TrimErr(e));
            }
        }

        public void ShowRoster(bool open)
        {
            _rosterOpen = open;
            if (_roster != null) _roster.gameObject.SetActive(open);
            if (_rosterTab != null) _rosterTab.SetActive(!open);
        }

        bool _narrow;
        float _layoutCheck;

        void ApplyResponsiveLayout()
        {
            _narrow = Screen.width < Screen.height || Screen.width < 700;
            if (_roster != null)
            {
                var w = _narrow ? 240f : 300f;
                var top = _narrow ? 64f : 72f;
                VillageChrome.Anchor(_roster, new Vector2(0, 0), new Vector2(0, 1), new Vector2(12, top), new Vector2(w, -top));
            }
            if (_chat != null)
            {
                var width = _narrow ? 300f : 384f;
                VillageChrome.Anchor(_chat, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-width - 12, 12), new Vector2(-12, _narrow ? -52f : -72f));
            }
        }

        public void OpenChat(PublicBot bot, bool loadHistory = true)
        {
            if (bot == null) return;
            _selected = bot;
            _ownerConversationId = null;
            _unread[bot.id] = 0;
            _chatOpen = true;
            _chat.gameObject.SetActive(true);
            PaintChatHeader();
            RebuildRoster();
            Residents?.SetSelected(bot.id);
            var pos = Residents != null ? Residents.WorldPosition(bot.id) : Vector3.zero;
            if (pos.sqrMagnitude < 0.01f && Town != null && !string.IsNullOrEmpty(bot.homePlaceId))
                pos = Town.PlaceWorld(bot.homePlaceId);
            if (pos.sqrMagnitude > 0.01f)
            {
                var look = pos + new Vector3(2.8f, 0.7f, 0f);
                Iso?.EaseTo(look, 30f);
            }
            _chatPoll = 5f;
            if (loadHistory) _ = LoadHistory(true);
        }

        public void OpenChatById(string id, bool loadHistory = true)
        {
            var bot = _bots.Find(b => b.id == id);
            if (bot != null) OpenChat(bot, loadHistory);
        }

        public void CloseChat()
        {
            _chatOpen = false;
            if (_chat != null) _chat.gameObject.SetActive(false);
            Residents?.SetSelected(null);
        }

        public void InjectHistory(IList<ChatMessageDto> messages, string typingStatus = null)
        {
            _history.Clear();
            if (messages != null)
            {
                foreach (var m in messages)
                    if (m != null) _history.Add(m);
            }
            SortHistory();
            _typingStatus = typingStatus;
            if (_selected != null)
            {
                _selected.thinking = !string.IsNullOrEmpty(typingStatus);
                if (_selected.thinking) _selected.presence = "thinking";
                PaintChatHeader();
                RebuildRoster();
            }
            RebuildHistory();
        }

        public void OnChatPush(string conversationId, ChatMessageDto message)
        {
            if (message == null) return;
            if (!string.IsNullOrEmpty(conversationId) && string.IsNullOrEmpty(message.conversationId))
                message.conversationId = conversationId;
            var botId = message.senderKind == "bot" ? message.senderId : _selected?.id;
            if (message.senderKind == "bot")
            {
                Residents?.ShowSpeech(message.senderId, Truncate(message.text, 72));
                Residents?.SetThinking(message.senderId, false, "");
            }
            if (_selected != null && _chatOpen && ForOpenChat(conversationId, message))
            {
                if (AlreadyHave(message)) return;
                _history.Add(message);
                SortHistory();
                RebuildHistory();
            }
            else if (!string.IsNullOrEmpty(botId) && (_selected == null || botId != _selected.id))
            {
                _unread.TryGetValue(botId, out var n);
                _unread[botId] = n + 1;
                RebuildRoster();
            }
        }

        public void OnTyping(string botId, bool active, string status)
        {
            Residents?.SetThinking(botId, active, status);
            if (_selected != null && botId == _selected.id)
            {
                _typingStatus = active ? (string.IsNullOrEmpty(status) ? "Thinking…" : status) : null;
                RebuildHistory();
            }
            var bot = _bots.Find(b => b.id == botId);
            if (bot != null)
            {
                bot.thinking = active;
                bot.thinkingStatus = status ?? "";
                RebuildRoster();
            }
        }

        public void OnBotUpsert(PublicBot bot)
        {
            if (bot == null) return;
            var i = _bots.FindIndex(b => b.id == bot.id);
            if (i >= 0) _bots[i] = bot;
            else _bots.Add(bot);
            RebuildRoster();
        }

        public void OnBotRemoved(string botId)
        {
            _bots.RemoveAll(b => b.id == botId);
            if (_selected != null && _selected.id == botId) CloseChat();
            Residents?.FadeOut(botId);
            RebuildRoster();
        }

        public void ShowLook()
        {
            if (_selected == null) return;
            HideModals();
            _modelIndex = Math.Max(0, Array.IndexOf(Models, _selected.model));
            _colorIndex = 0;
            for (var i = 0; i < Accents.Length; i++)
            {
                if (string.Equals(Accents[i], _selected.color, StringComparison.OrdinalIgnoreCase))
                    _colorIndex = i;
            }
            if (_modelBtn != null) _modelBtn.GetComponentInChildren<Text>().text = "Model: " + Models[_modelIndex];
            if (_colorBtn != null) _colorBtn.GetComponent<Image>().color = TownCoords.ParseHex(Accents[_colorIndex], VillageChrome.Coral);
            RefreshPreview();
            _lookRoot.SetActive(true);
            _modal.gameObject.SetActive(true);
        }

        public void ShowSettings()
        {
            HideModals();
            _setUrl.text = Api.BaseUrl;
            _setToken.text = Api.OwnerToken;
            _settingsRoot.SetActive(true);
            _modal.gameObject.SetActive(true);
        }

        public void HideModals()
        {
            if (_modal == null) return;
            if (_lookRoot != null) _lookRoot.SetActive(false);
            if (_settingsRoot != null) _settingsRoot.SetActive(false);
            _modal.gameObject.SetActive(false);
        }

        void Update()
        {
            _shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_modal != null && _modal.gameObject.activeSelf) HideModals();
                else if (_chatOpen) CloseChat();
            }

            if (_chatOpen && _composer != null && _composer.isFocused && Input.GetKeyDown(KeyCode.Return) && !_shiftHeld)
            {
                var t = _composer.text;
                if (t.EndsWith("\n")) t = t.Substring(0, t.Length - 1);
                _composer.text = t;
                _ = Send();
            }

            if (_chatOpen && _selected != null)
            {
                _chatPoll -= Time.unscaledDeltaTime;
                if (_chatPoll <= 0f)
                {
                    _chatPoll = 5f;
                    _ = LoadHistory(false);
                }
            }

            _layoutCheck -= Time.unscaledDeltaTime;
            if (_layoutCheck > 0f) return;
            _layoutCheck = 0.4f;
            var narrow = Screen.width < Screen.height || Screen.width < 700;
            if (narrow == _narrow) return;
            var becameNarrow = narrow && !_narrow;
            ApplyResponsiveLayout();
            if (becameNarrow) ShowRoster(false);
        }

        void OnWorldRay(Ray ray)
        {
            EnsureLists();
            if (Residents != null && Residents.TryPick(ray, out var id))
            {
                var bot = _bots.Find(b => b != null && b.id == id);
                if (bot != null)
                {
                    OpenChat(bot);
                    return;
                }
            }
            if (Town != null && Town.TryPickPlace(ray, out var placeId))
            {
                var bot = _bots.Find(b => b != null && b.homePlaceId == placeId);
                if (bot != null) OpenChat(bot);
            }
        }

        async System.Threading.Tasks.Task LoadHistory(bool replace = true)
        {
            if (_selected == null) return;
            try
            {
                var json = await Api.Get($"/api/v1/owner/bots/{_selected.id}/messages?limit=80");
                var wrap = OwnerJson.Messages(json);
                if (wrap?.conversation != null && !string.IsNullOrEmpty(wrap.conversation.id))
                    _ownerConversationId = wrap.conversation.id;
                var list = new List<ChatMessageDto>();
                list.AddRange(wrap.messages ?? Array.Empty<ChatMessageDto>());
                try
                {
                    var convsJson = await Api.Get("/api/v1/owner/conversations");
                    var convs = JsonUtility.FromJson<ConvsWrap>(SnapshotJson.Sanitize(convsJson));
                    if (convs?.conversations != null)
                    {
                        foreach (var c in convs.conversations)
                        {
                            if (c == null || c.kind != "bot_bot") continue;
                            if (c.botId != _selected.id && c.peerBotId != _selected.id) continue;
                            var peerJson = await Api.Get($"/api/v1/owner/conversations/{c.id}/messages?limit=40");
                            foreach (var m in OwnerJson.Messages(peerJson).messages ?? Array.Empty<ChatMessageDto>())
                            {
                                if (m == null) continue;
                                if (m.text != null && !m.text.StartsWith("✉ ")) m.text = "✉ " + m.text;
                                list.Add(m);
                            }
                        }
                    }
                }
                catch
                {
                    /* peer mail is optional */
                }
                list.Sort((a, b) => a.createdAt.CompareTo(b.createdAt));
                if (replace) InjectHistory(list, _typingStatus);
                else MergeHistory(list);
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
        }

        bool ForOpenChat(string conversationId, ChatMessageDto message)
        {
            if (_selected == null) return false;
            if (message.senderId == _selected.id) return true;
            if (string.IsNullOrEmpty(_ownerConversationId))
            {
                if (message.senderKind == "owner")
                {
                    if (!string.IsNullOrEmpty(message.conversationId)) _ownerConversationId = message.conversationId;
                    else if (!string.IsNullOrEmpty(conversationId)) _ownerConversationId = conversationId;
                    return true;
                }
                return false;
            }
            if (conversationId == _ownerConversationId) return true;
            if (message.conversationId == _ownerConversationId) return true;
            return false;
        }

        bool AlreadyHave(ChatMessageDto message)
        {
            if (message == null) return true;
            if (!string.IsNullOrEmpty(message.id) && _history.Exists(m => m.id == message.id)) return true;
            if (!string.IsNullOrEmpty(message.externalId) && _history.Exists(m => m.externalId == message.externalId))
                return true;
            return false;
        }

        void MergeHistory(IList<ChatMessageDto> messages)
        {
            if (messages == null) return;
            var added = false;
            foreach (var m in messages)
            {
                if (m == null || AlreadyHave(m)) continue;
                _history.Add(m);
                added = true;
            }
            if (!added) return;
            SortHistory();
            RebuildHistory();
        }

        void SortHistory()
        {
            _history.Sort((a, b) => a.createdAt.CompareTo(b.createdAt));
        }

        [Serializable]
        class ConvsWrap
        {
            public ChatConversation[] conversations;
        }

        async System.Threading.Tasks.Task Send()
        {
            if (_selected == null || _composer == null) return;
            var text = (_composer.text ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return;
            _composer.text = "";
            try
            {
                var json = await Api.Post(
                    $"/api/v1/owner/bots/{_selected.id}/messages",
                    "{\"text\":" + OwnerJson.Q(text) + "}");
                var sent = OwnerJson.Sent(json);
                if (sent?.conversation != null && !string.IsNullOrEmpty(sent.conversation.id))
                    _ownerConversationId = sent.conversation.id;
                if (sent?.message != null) OnChatPush(sent.message.conversationId, sent.message);
                _typingStatus = "A letter arrived…";
                RebuildHistory();
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
        }

        async void SaveLook()
        {
            if (_selected == null) return;
            try
            {
                var color = Accents[_colorIndex % Accents.Length];
                var model = Models[_modelIndex % Models.Length];
                var json = await Api.Patch(
                    $"/api/v1/owner/bots/{_selected.id}",
                    "{\"color\":" + OwnerJson.Q(color) + ",\"model\":" + OwnerJson.Q(model) + "}");
                var wrap = JsonUtility.FromJson<CreateBotResponse>(SnapshotJson.Sanitize(json));
                if (wrap?.bot != null)
                {
                    OnBotUpsert(wrap.bot);
                    _selected = wrap.bot;
                    PaintChatHeader();
                }
                HideModals();
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
        }

        void SaveSettings()
        {
            Api.BaseUrl = (_setUrl.text ?? "").Trim().TrimEnd('/');
            Api.OwnerToken = (_setToken.text ?? "").Trim();
            Api.SavePrefs();
            HideModals();
            RefreshBots();
        }

        void BuildRoster(Transform parent)
        {
            var img = VillageChrome.Panel(parent, "Roster", VillageChrome.Parchment);
            _roster = img.rectTransform;
            VillageChrome.Anchor(_roster, new Vector2(0, 0), new Vector2(0, 1), new Vector2(16, 72), new Vector2(300, -72));

            var title = VillageChrome.Label(_roster, "Title", "VILLAGE", 13, VillageChrome.Teal);
            VillageChrome.Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -36), new Vector2(-16, -12));

            var head = VillageChrome.Label(_roster, "Head", "Bots", 22, VillageChrome.Ink);
            VillageChrome.Anchor(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -68), new Vector2(-16, -38));

            _syncNote = VillageChrome.Label(_roster, "Sync", "Synced from Grok Bot", 12, VillageChrome.Muted);
            VillageChrome.Anchor(_syncNote.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -104), new Vector2(-16, -72));
            SetLastSync(_lastSyncAt);

            var gear = VillageChrome.Btn(_roster, "Settings", "Settings", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(gear.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 52));
            gear.onClick.AddListener(ShowSettings);

            var hide = VillageChrome.Btn(_roster, "Hide", "‹", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(hide.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -28), new Vector2(18, 4));
            hide.onClick.AddListener(() => ShowRoster(false));

            var scrollGo = new GameObject("List", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(_roster, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            VillageChrome.Anchor(scrollRt, Vector2.zero, Vector2.one, new Vector2(8, 64), new Vector2(-8, -112));
            scrollGo.GetComponent<Image>().color = new Color(1, 1, 1, 0.04f);
            scrollGo.GetComponent<Image>().raycastTarget = true;
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scrollGo.transform, false);
            _rosterList = content.GetComponent<RectTransform>();
            _rosterList.anchorMin = new Vector2(0, 1);
            _rosterList.anchorMax = new Vector2(1, 1);
            _rosterList.pivot = new Vector2(0f, 1f);
            _rosterList.anchoredPosition = Vector2.zero;
            _rosterList.sizeDelta = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6;
            vlg.padding = new RectOffset(10, 10, 6, 6);
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = _rosterList;
            sr.horizontal = false;
            sr.viewport = scrollRt;

            var reopen = VillageChrome.Btn(parent, "RosterTab", "Bots", VillageChrome.Parchment, VillageChrome.Ink);
            VillageChrome.Anchor(reopen.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -96), new Vector2(92, -64));
            reopen.onClick.AddListener(() => ShowRoster(true));
            _rosterTab = reopen.gameObject;
            _rosterTab.SetActive(false);
        }

        void BuildChat(Transform parent)
        {
            var img = VillageChrome.Panel(parent, "Chat", VillageChrome.Parchment);
            _chat = img.rectTransform;
            VillageChrome.Anchor(_chat, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-400, 16), new Vector2(-16, -72));

            var header = VillageChrome.Panel(_chat, "Header", VillageChrome.ParchmentDeep);
            VillageChrome.Anchor(header.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -64), new Vector2(-10, -10));
            _chatDot = VillageChrome.Dot(header.transform, VillageChrome.Offline, 12);
            var dotRt = _chatDot.rectTransform;
            dotRt.anchoredPosition = new Vector2(22, 0);

            _chatName = VillageChrome.Label(header.transform, "Name", "", 20, VillageChrome.Ink);
            VillageChrome.Anchor(_chatName.rectTransform, new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(40, 0), new Vector2(-128, -4));
            _chatTitle = VillageChrome.Label(header.transform, "Title", "", 13, VillageChrome.Muted);
            VillageChrome.Anchor(_chatTitle.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(40, 4), new Vector2(-128, 0));

            var more = VillageChrome.Btn(header.transform, "Menu", "Look", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(more.GetComponent<RectTransform>(), new Vector2(1, 0.18f), new Vector2(1, 0.82f), new Vector2(-118, 0), new Vector2(-40, 0));
            more.onClick.AddListener(ShowLook);

            var close = VillageChrome.Btn(header.transform, "Close", "X", VillageChrome.Cream, VillageChrome.Ink);
            VillageChrome.Anchor(close.GetComponent<RectTransform>(), new Vector2(1, 0.18f), new Vector2(1, 0.82f), new Vector2(-34, 0), new Vector2(-8, 0));
            close.onClick.AddListener(CloseChat);

            var histGo = new GameObject("History", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            histGo.transform.SetParent(_chat, false);
            var histRt = histGo.GetComponent<RectTransform>();
            VillageChrome.Anchor(histRt, Vector2.zero, Vector2.one, new Vector2(10, 86), new Vector2(-10, -74));
            histGo.GetComponent<Image>().color = new Color(1, 0.98f, 0.94f, 0.35f);
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(histGo.transform, false);
            _historyRt = content.GetComponent<RectTransform>();
            _historyRt.anchorMin = new Vector2(0, 0);
            _historyRt.anchorMax = new Vector2(1, 0);
            _historyRt.pivot = new Vector2(0f, 0f);
            _historyRt.anchoredPosition = Vector2.zero;
            _historyRt.sizeDelta = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childAlignment = TextAnchor.LowerCenter;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _historyPad = new GameObject("TopPad", typeof(RectTransform), typeof(LayoutElement));
            _historyPad.transform.SetParent(content.transform, false);
            var padLe = _historyPad.GetComponent<LayoutElement>();
            padLe.minHeight = 8;
            padLe.flexibleHeight = 0;
            _historyScroll = histGo.GetComponent<ScrollRect>();
            _historyScroll.content = _historyRt;
            _historyScroll.horizontal = false;
            _historyScroll.viewport = histRt;
            _historyScroll.verticalNormalizedPosition = 0f;

            _composer = VillageChrome.Field(_chat, "Composer", "Write to them…  Enter to send", true);
            VillageChrome.Anchor(_composer.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(10, 10), new Vector2(-86, 74));
            var send = VillageChrome.Btn(_chat, "Send", "Send", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(send.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-78, 10), new Vector2(-10, 74));
            send.onClick.AddListener(() => { _ = Send(); });
        }

        void BuildModal(Transform parent)
        {
            var dim = VillageChrome.Panel(parent, "Modal", VillageChrome.Dim);
            dim.sprite = null;
            dim.type = Image.Type.Simple;
            _modal = dim.rectTransform;
            VillageChrome.Stretch(_modal);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(HideModals);

            _lookRoot = Card(_modal, "Look", new Vector2(460, 340));
            BuildLook(_lookRoot.transform);
            _settingsRoot = Card(_modal, "Settings", new Vector2(460, 280));
            BuildSettings(_settingsRoot.transform);
        }

        GameObject Card(Transform parent, string name, Vector2 size)
        {
            var img = VillageChrome.Panel(parent, name, VillageChrome.Parchment);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var stop = img.gameObject.AddComponent<Button>();
            stop.transition = Selectable.Transition.None;
            return img.gameObject;
        }

        void BuildLook(Transform root)
        {
            var title = VillageChrome.Label(root, "T", "Appearance", 22, VillageChrome.Ink, TextAnchor.MiddleLeft);
            VillageChrome.Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));

            _modelBtn = VillageChrome.Btn(root, "Model", "Model: Mage", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(_modelBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.55f, 1), new Vector2(20, -104), new Vector2(-8, -60));
            _modelBtn.onClick.AddListener(() =>
            {
                _modelIndex = (_modelIndex + 1) % Models.Length;
                _modelBtn.GetComponentInChildren<Text>().text = "Model: " + Models[_modelIndex];
                RefreshPreview();
            });

            _colorBtn = VillageChrome.Btn(root, "Color", "Accent colour", VillageChrome.Coral, Color.white);
            VillageChrome.Anchor(_colorBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.55f, 1), new Vector2(20, -156), new Vector2(-8, -112));
            _colorBtn.onClick.AddListener(() =>
            {
                _colorIndex = (_colorIndex + 1) % Accents.Length;
                _colorBtn.GetComponent<Image>().color = TownCoords.ParseHex(Accents[_colorIndex], VillageChrome.Coral);
                RefreshPreview();
            });

            var preview = VillageChrome.Panel(root, "Preview", VillageChrome.Cream);
            VillageChrome.Anchor(preview.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -200), new Vector2(-20, -48));
            _previewSwatch = preview;
            var rawGo = new GameObject("Raw", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            rawGo.transform.SetParent(preview.transform, false);
            _previewImage = rawGo.GetComponent<RawImage>();
            VillageChrome.Stretch(_previewImage.rectTransform, 8, 28, 8, 8);
            _previewLabel = VillageChrome.Label(preview.transform, "P", "Mage", 13, VillageChrome.Ink, TextAnchor.LowerCenter);
            VillageChrome.Anchor(_previewLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(6, 4), new Vector2(-6, 26));

            var hint = VillageChrome.Label(root, "Hint", "Create and delete bots in the Grok Bot app. The village mirrors that roster.", 13, VillageChrome.Muted);
            VillageChrome.Anchor(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 64), new Vector2(-20, 120));

            var save = VillageChrome.Btn(root, "Save", "Save look", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(save.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 16), new Vector2(-20, 56));
            save.onClick.AddListener(SaveLook);
        }

        void BuildSettings(Transform root)
        {
            var t = VillageChrome.Label(root, "T", "Village connection", 20, VillageChrome.Ink);
            VillageChrome.Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));
            _setUrl = VillageChrome.Field(root, "Url", "Server URL", false);
            VillageChrome.Anchor(_setUrl.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -100), new Vector2(-20, -60));
            _setToken = VillageChrome.Field(root, "Token", "Owner token", false);
            VillageChrome.Anchor(_setToken.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -152), new Vector2(-20, -112));
            _setToken.contentType = TMP_InputField.ContentType.Password;
            var save = VillageChrome.Btn(root, "Save", "Save", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(save.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 16), new Vector2(-20, 56));
            save.onClick.AddListener(SaveSettings);
        }

        void RefreshPreview()
        {
            var model = Models[_modelIndex % Models.Length];
            var hex = Accents[_colorIndex % Accents.Length];
            var color = TownCoords.ParseHex(hex, VillageChrome.Coral);
            if (_previewLabel != null) _previewLabel.text = model;
            if (_previewSwatch != null) _previewSwatch.color = Color.Lerp(VillageChrome.Cream, color, 0.25f);
            if (_previewCam == null)
            {
                var camGo = new GameObject("BotPreviewCam");
                _previewCam = camGo.AddComponent<Camera>();
                _previewCam.clearFlags = CameraClearFlags.SolidColor;
                _previewCam.backgroundColor = new Color(0.93f, 0.86f, 0.74f, 1f);
                _previewCam.fieldOfView = 26f;
                _previewCam.nearClipPlane = 0.1f;
                _previewCam.farClipPlane = 20f;
                _previewCam.depth = -8;
                _previewCam.cullingMask = ~0;
                _previewRt = new RenderTexture(256, 320, 16);
                _previewCam.targetTexture = _previewRt;
                if (_previewImage != null) _previewImage.texture = _previewRt;
            }
            if (_previewGo != null)
            {
                if (Application.isPlaying) Destroy(_previewGo);
                else DestroyImmediate(_previewGo);
            }
            var pos = new Vector3(180f, 0f, 180f);
            try
            {
                _previewGo = StylizedKit.Humanoid(null, pos, color, model);
                _previewGo.name = "LookPreview";
                var lightGo = new GameObject("PreviewLight");
                lightGo.transform.SetParent(_previewGo.transform, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.35f;
                light.color = new Color(1f, 0.95f, 0.88f);
                lightGo.transform.rotation = Quaternion.Euler(28f, 140f, 0f);
                _previewCam.transform.position = pos + new Vector3(0.2f, 1.2f, 2.2f);
                _previewCam.transform.LookAt(pos + Vector3.up * 0.9f);
                _previewCam.Render();
            }
            catch (Exception e)
            {
                Debug.LogWarning("VillageUi preview: " + e.Message);
            }
        }

        void RebuildRoster()
        {
            foreach (var go in _rosterRows)
            {
                if (go == null) continue;
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _rosterRows.Clear();
            if (_rosterList == null) return;
            foreach (var bot in _bots)
            {
                var row = VillageChrome.Panel(_rosterList, bot.id, _selected != null && _selected.id == bot.id ? VillageChrome.ParchmentDeep : VillageChrome.Cream);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 52;
                le.preferredHeight = 52;
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                var captured = bot;
                btn.onClick.AddListener(() => OpenChat(captured));
                var dot = VillageChrome.Dot(row.transform, VillageChrome.PresenceColor(bot.presence, bot.thinking));
                dot.rectTransform.anchoredPosition = new Vector2(16, 0);
                var name = VillageChrome.Label(row.transform, "N", bot.name, 16, VillageChrome.Ink);
                name.enableWordWrapping = false;
                name.overflowMode = TextOverflowModes.Overflow;
                VillageChrome.Anchor(name.rectTransform, new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(30, 0), new Vector2(-40, -4));
                var sub = VillageChrome.Label(row.transform, "S", string.IsNullOrEmpty(bot.title) ? bot.presence : bot.title, 12, VillageChrome.Muted);
                sub.enableWordWrapping = false;
                sub.overflowMode = TextOverflowModes.Overflow;
                VillageChrome.Anchor(sub.rectTransform, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(30, 4), new Vector2(-40, 0));
                _unread.TryGetValue(bot.id, out var n);
                if (n > 0)
                {
                    var badge = VillageChrome.Panel(row.transform, "Badge", VillageChrome.Coral);
                    var brt = badge.rectTransform;
                    brt.anchorMin = brt.anchorMax = new Vector2(1, 0.5f);
                    brt.sizeDelta = new Vector2(22, 22);
                    brt.anchoredPosition = new Vector2(-16, 0);
                    VillageChrome.Label(badge.transform, "N", n.ToString(), 12, Color.white, TextAnchor.MiddleCenter);
                    VillageChrome.Stretch(badge.transform.GetChild(0) as RectTransform);
                }
                _rosterRows.Add(row.gameObject);
            }
        }

        void RebuildHistory()
        {
            foreach (var go in _bubbles)
            {
                if (go == null) continue;
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            _bubbles.Clear();
            if (_historyRt == null) return;
            if (_historyPad != null) _historyPad.transform.SetAsFirstSibling();
            foreach (var msg in _history)
            {
                var mine = msg.senderKind == "owner";
                var row = new GameObject(msg.id ?? "m", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(_historyRt, false);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childAlignment = TextAnchor.UpperCenter;
                h.padding = new RectOffset(4, 4, 0, 0);
                h.spacing = 8;
                var rowLe = row.GetComponent<LayoutElement>();
                rowLe.minHeight = 48;
                rowLe.flexibleWidth = 1;

                GameObject Spacer()
                {
                    var s = new GameObject("Pad", typeof(RectTransform), typeof(LayoutElement));
                    s.transform.SetParent(row.transform, false);
                    var le = s.GetComponent<LayoutElement>();
                    le.flexibleWidth = 1;
                    le.minWidth = 28;
                    return s;
                }

                if (mine) Spacer();
                else
                {
                    var col = TownCoords.ParseHex(_selected?.color ?? "#c4456a", VillageChrome.Coral);
                    var dot = VillageChrome.Dot(row.transform, col, 14);
                    var dle = dot.gameObject.AddComponent<LayoutElement>();
                    dle.minWidth = 14;
                    dle.minHeight = 14;
                    dle.preferredWidth = 14;
                    dle.preferredHeight = 14;
                    dle.flexibleWidth = 0;
                }
                var bg = mine ? VillageChrome.JosefBubble : VillageChrome.Cream;
                var fg = mine ? Color.white : VillageChrome.Ink;
                var panel = VillageChrome.Panel(row.transform, "Bubble", bg);
                var ple = panel.gameObject.AddComponent<LayoutElement>();
                ple.flexibleWidth = 3;
                ple.minWidth = 160;
                ple.preferredWidth = 260;
                var body = MarkdownRich.ToRich(msg.text ?? "");
                var stamp = FormatTime(msg.createdAt);
                var who = mine ? "Josef" : (msg.senderName ?? "bot");
                var origin = string.Equals(msg.source, "app", StringComparison.OrdinalIgnoreCase)
                    ? "  <size=11><color=#8A7060>app</color></size>"
                    : "";
                var text = VillageChrome.Label(panel.transform, "Body", $"<b>{who}</b>  <size=12>{stamp}</size>{origin}\n{body}", 15, fg);
                text.alignment = mine ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
                text.enableWordWrapping = true;
                VillageChrome.Stretch(text.rectTransform, 14, 10, 14, 12);
                const float innerW = 232f;
                var th = PreferredTextHeight(text, innerW);
                var bubbleH = Mathf.Max(48f, th + 24f);
                ple.minHeight = bubbleH;
                ple.preferredHeight = bubbleH;
                rowLe.minHeight = bubbleH;
                rowLe.preferredHeight = bubbleH;
                var url = MarkdownRich.FirstUrl(msg.text);
                if (!string.IsNullOrEmpty(url))
                {
                    var b = panel.gameObject.AddComponent<Button>();
                    b.onClick.AddListener(() => Application.OpenURL(url));
                }
                if (!mine) Spacer();
                _bubbles.Add(row);
            }

            if (!string.IsNullOrEmpty(_typingStatus))
            {
                var row = VillageChrome.Panel(_historyRt, "Typing", new Color(0.94f, 0.88f, 0.78f, 0.95f));
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 36;
                le.preferredHeight = 36;
                _typingText = VillageChrome.Label(row.transform, "T", "● ● ●  " + _typingStatus, 14, VillageChrome.Muted);
                VillageChrome.Stretch(_typingText.rectTransform, 12, 6, 12, 6);
                _typingRow = row.gameObject;
                _bubbles.Add(row.gameObject);
            }

            Canvas.ForceUpdateCanvases();
            if (_historyPad != null && _historyScroll != null && _historyScroll.viewport != null)
            {
                var used = 0f;
                foreach (Transform c in _historyRt)
                {
                    if (c.gameObject == _historyPad) continue;
                    var le = c.GetComponent<LayoutElement>();
                    used += (le != null ? Mathf.Max(le.minHeight, le.preferredHeight) : 48f) + 8f;
                }
                var viewH = _historyScroll.viewport.rect.height;
                if (viewH < 8f) viewH = 420f;
                var padLe = _historyPad.GetComponent<LayoutElement>();
                padLe.minHeight = Mathf.Max(4f, viewH - used - 24f);
                padLe.preferredHeight = padLe.minHeight;
                padLe.flexibleHeight = 0;
                _historyPad.transform.SetAsFirstSibling();
            }
            Canvas.ForceUpdateCanvases();
            if (_historyScroll != null) _historyScroll.verticalNormalizedPosition = 0f;
        }

        void PaintChatHeader()
        {
            if (_selected == null) return;
            if (_chatName != null) _chatName.text = _selected.name;
            if (_chatTitle != null) _chatTitle.text = string.IsNullOrEmpty(_selected.title) ? _selected.model : _selected.title;
            if (_chatDot != null) _chatDot.color = VillageChrome.PresenceColor(_selected.presence, _selected.thinking);
        }

        void Hint(string s)
        {
            if (_statusHint != null) _statusHint.text = s ?? "";
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        static bool NeedsToken(Exception e) => e.Message.Contains("401") || e.Message.Contains("owner token");

        static string TrimErr(Exception e)
        {
            var m = e.Message ?? "";
            return m.Length > 140 ? m.Substring(0, 140) : m;
        }

        static string Truncate(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }

        static float PreferredTextHeight(TMP_Text t, float width)
        {
            if (t == null) return 40f;
            return t.GetPreferredValues(t.text, width, 0f).y;
        }

        static string FormatTime(long ms)
        {
            if (ms <= 0) return "";
            try
            {
                var dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime();
                return dt.ToString("d MMM, HH:mm");
            }
            catch
            {
                return "";
            }
        }
    }
}
