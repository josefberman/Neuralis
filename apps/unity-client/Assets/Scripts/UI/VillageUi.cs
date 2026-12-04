using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Neuralis
{
    public class VillageUi : MonoBehaviour
    {
        static readonly string[] Models = { "Mage", "Barbarian", "Rogue", "Knight" };
        static readonly string[] Accents = { "#c4456a", "#4db8a6", "#c85e52", "#4a6280", "#2ebfb0", "#dc7a90" };

        public OwnerApi Api = OwnerApi.FromPrefs();
        public ResidentView Residents;
        public IsoRtsCamera Iso;

        [NonSerialized] List<PublicBot> _bots = new();
        [NonSerialized] Dictionary<string, int> _unread = new();
        [NonSerialized] List<ChatMessageDto> _history = new();
        [NonSerialized] List<GameObject> _rosterRows = new();
        [NonSerialized] List<GameObject> _bubbles = new();

        PublicBot _selected;
        string _typingStatus;
        bool _rosterOpen = true;
        bool _chatOpen;
        bool _shiftHeld;
        int _modelIndex;
        int _colorIndex;
        GameObject _previewGo;
        string _revealedKey;

        Canvas _canvas;
        RectTransform _roster;
        GameObject _rosterTab;
        RectTransform _chat;
        RectTransform _modal;
        RectTransform _rosterList;
        RectTransform _historyRt;
        ScrollRect _historyScroll;
        InputField _composer;
        Text _chatName;
        Text _chatTitle;
        Image _chatDot;
        GameObject _typingRow;
        Text _typingText;
        Text _statusHint;
        InputField _addName;
        InputField _addTitle;
        InputField _addHook;
        InputField _addSecret;
        Text _previewLabel;
        Image _previewSwatch;
        RawImage _previewImage;
        Camera _previewCam;
        RenderTexture _previewRt;
        InputField _setUrl;
        InputField _setToken;
        GameObject _addRoot;
        GameObject _deleteRoot;
        GameObject _settingsRoot;
        GameObject _keyRoot;
        Text _keyText;
        Text _deleteCopy;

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
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 1000);
            scaler.matchWidthOrHeight = 0.5f;

            BuildRoster(root.transform);
            BuildChat(root.transform);
            BuildModal(root.transform);
            _statusHint = VillageChrome.Label(root.transform, "Hint", "", 14, VillageChrome.Muted, TextAnchor.LowerLeft);
            VillageChrome.Anchor(_statusHint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(16, 12), new Vector2(420, 36));
            CloseChat();
            HideModals();
        }

        public void SetWorldCamera(Camera cam)
        {
            if (_canvas != null) _canvas.worldCamera = cam;
        }

        public void ApplyBots(PublicBot[] bots)
        {
            EnsureLists();
            _bots.Clear();
            if (bots != null)
            {
                foreach (var b in bots)
                    if (b != null && !string.IsNullOrEmpty(b.id)) _bots.Add(b);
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
        }

        public async void RefreshBots()
        {
            try
            {
                var json = await Api.Get("/api/v1/owner/bots");
                ApplyBots(OwnerJson.Bots(json).bots);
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

        public void OpenChat(PublicBot bot, bool loadHistory = true)
        {
            if (bot == null) return;
            _selected = bot;
            _unread[bot.id] = 0;
            _chatOpen = true;
            _chat.gameObject.SetActive(true);
            PaintChatHeader();
            RebuildRoster();
            Residents?.SetSelected(bot.id);
            var pos = Residents != null ? Residents.WorldPosition(bot.id) : Vector3.zero;
            if (pos.sqrMagnitude > 0.01f) Iso?.EaseTo(pos, 18f);
            if (loadHistory) _ = LoadHistory();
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
            _typingStatus = typingStatus;
            RebuildHistory();
        }

        public void OnChatPush(string conversationId, ChatMessageDto message)
        {
            if (message == null) return;
            var botId = message.senderKind == "bot" ? message.senderId : _selected?.id;
            if (message.senderKind == "bot")
            {
                Residents?.ShowSpeech(message.senderId, Truncate(message.text, 72));
                Residents?.SetThinking(message.senderId, false, "");
            }
            if (_selected != null && _chatOpen && (message.senderId == _selected.id || message.senderKind == "owner"))
            {
                if (_history.Exists(m => m.id == message.id)) return;
                _history.Add(message);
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

        public void ShowAddBot()
        {
            HideModals();
            _revealedKey = null;
            _addName.text = "";
            _addTitle.text = "";
            _addHook.text = "";
            _addSecret.text = "";
            _modelIndex = 0;
            _colorIndex = 0;
            RefreshPreview();
            _addRoot.SetActive(true);
            _modal.gameObject.SetActive(true);
        }

        public void ShowDeleteConfirm()
        {
            if (_selected == null) return;
            HideModals();
            _deleteCopy.text = $"Send {_selected.name} away? Their house plot is freed and chat is purged.";
            _deleteRoot.SetActive(true);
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

        public void ShowKeyOnce(string key)
        {
            HideModals();
            _revealedKey = key;
            _keyText.text = key;
            _keyRoot.SetActive(true);
            _modal.gameObject.SetActive(true);
        }

        public void HideModals()
        {
            if (_modal == null) return;
            _addRoot.SetActive(false);
            _deleteRoot.SetActive(false);
            _settingsRoot.SetActive(false);
            _keyRoot.SetActive(false);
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
        }

        void OnWorldRay(Ray ray)
        {
            if (Residents != null && Residents.TryPick(ray, out var id))
            {
                var bot = _bots.Find(b => b.id == id);
                if (bot != null) OpenChat(bot);
            }
        }

        async System.Threading.Tasks.Task LoadHistory()
        {
            if (_selected == null) return;
            try
            {
                var json = await Api.Get($"/api/v1/owner/bots/{_selected.id}/messages?limit=80");
                var list = new List<ChatMessageDto>();
                list.AddRange(OwnerJson.Messages(json).messages ?? Array.Empty<ChatMessageDto>());
                try
                {
                    var convsJson = await Api.Get("/api/v1/owner/conversations");
                    var wrap = JsonUtility.FromJson<ConvsWrap>(SnapshotJson.Sanitize(convsJson));
                    if (wrap?.conversations != null)
                    {
                        foreach (var c in wrap.conversations)
                        {
                            if (c == null || c.kind != "bot_bot") continue;
                            if (c.botId != _selected.id && c.peerBotId != _selected.id) continue;
                            var peerJson = await Api.Get($"/api/v1/owner/conversations/{c.id}/messages?limit=40");
                            foreach (var m in OwnerJson.Messages(peerJson).messages ?? Array.Empty<ChatMessageDto>())
                            {
                                if (m == null) continue;
                                m.text = "✉ " + m.text;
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
                InjectHistory(list, _typingStatus);
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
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
                if (sent?.message != null) OnChatPush(sent.message.conversationId, sent.message);
                _typingStatus = "A letter arrived…";
                RebuildHistory();
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
        }

        async void SubmitAdd()
        {
            try
            {
                var body = OwnerJson.CreateBotBody(
                    _addName.text,
                    _addTitle.text,
                    Accents[_colorIndex % Accents.Length],
                    Models[_modelIndex % Models.Length],
                    _addHook.text,
                    _addSecret.text);
                var json = await Api.Post("/api/v1/owner/bots", body);
                var created = OwnerJson.Created(json);
                if (created?.bot != null) OnBotUpsert(created.bot);
                if (!string.IsNullOrEmpty(created?.apiKey)) ShowKeyOnce(created.apiKey);
                else HideModals();
                RefreshBots();
            }
            catch (Exception e)
            {
                Hint(TrimErr(e));
            }
        }

        async void ConfirmDelete()
        {
            if (_selected == null) return;
            var id = _selected.id;
            try
            {
                await Api.Delete($"/api/v1/owner/bots/{id}");
                HideModals();
                OnBotRemoved(id);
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

            var add = VillageChrome.Btn(_roster, "Add", "Add bot", VillageChrome.Coral, Color.white);
            VillageChrome.Anchor(add.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -112), new Vector2(-16, -76));
            add.onClick.AddListener(ShowAddBot);

            var gear = VillageChrome.Btn(_roster, "Settings", "Settings", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(gear.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 52));
            gear.onClick.AddListener(ShowSettings);

            var hide = VillageChrome.Btn(_roster, "Hide", "‹", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(hide.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -28), new Vector2(18, 4));
            hide.onClick.AddListener(() => ShowRoster(false));

            var scrollGo = new GameObject("List", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollGo.transform.SetParent(_roster, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            VillageChrome.Anchor(scrollRt, Vector2.zero, Vector2.one, new Vector2(8, 64), new Vector2(-8, -124));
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
            VillageChrome.Anchor(reopen.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -64), new Vector2(96, -20));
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

            var more = VillageChrome.Btn(header.transform, "Menu", "Delete", VillageChrome.Coral, Color.white);
            VillageChrome.Anchor(more.GetComponent<RectTransform>(), new Vector2(1, 0.18f), new Vector2(1, 0.82f), new Vector2(-118, 0), new Vector2(-40, 0));
            more.onClick.AddListener(ShowDeleteConfirm);

            var close = VillageChrome.Btn(header.transform, "Close", "✕", VillageChrome.Cream, VillageChrome.Ink);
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

            _addRoot = Card(_modal, "AddBot", new Vector2(520, 560));
            BuildAdd(_addRoot.transform);
            _deleteRoot = Card(_modal, "Delete", new Vector2(420, 220));
            BuildDelete(_deleteRoot.transform);
            _settingsRoot = Card(_modal, "Settings", new Vector2(460, 280));
            BuildSettings(_settingsRoot.transform);
            _keyRoot = Card(_modal, "ApiKey", new Vector2(520, 280));
            BuildKey(_keyRoot.transform);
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

        void BuildAdd(Transform root)
        {
            var title = VillageChrome.Label(root, "T", "Add a village bot", 22, VillageChrome.Ink, TextAnchor.MiddleLeft);
            VillageChrome.Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));

            _addName = VillageChrome.Field(root, "Name", "Name", false);
            VillageChrome.Anchor(_addName.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.58f, 1), new Vector2(20, -96), new Vector2(-8, -56));
            _addTitle = VillageChrome.Field(root, "Title", "Title / description", false);
            VillageChrome.Anchor(_addTitle.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.58f, 1), new Vector2(20, -144), new Vector2(-8, -104));

            var modelBtn = VillageChrome.Btn(root, "Model", "Model: Mage", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(modelBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.58f, 1), new Vector2(20, -192), new Vector2(-8, -152));
            modelBtn.onClick.AddListener(() =>
            {
                _modelIndex = (_modelIndex + 1) % Models.Length;
                modelBtn.GetComponentInChildren<Text>().text = "Model: " + Models[_modelIndex];
                RefreshPreview();
            });

            var colorBtn = VillageChrome.Btn(root, "Color", "Accent colour", VillageChrome.Coral, Color.white);
            VillageChrome.Anchor(colorBtn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0.58f, 1), new Vector2(20, -240), new Vector2(-8, -200));
            colorBtn.onClick.AddListener(() =>
            {
                _colorIndex = (_colorIndex + 1) % Accents.Length;
                colorBtn.GetComponent<Image>().color = TownCoords.ParseHex(Accents[_colorIndex], VillageChrome.Coral);
                RefreshPreview();
            });

            _addHook = VillageChrome.Field(root, "Hook", "Brain webhook URL (optional)", false);
            VillageChrome.Anchor(_addHook.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -288), new Vector2(-20, -248));
            _addSecret = VillageChrome.Field(root, "Secret", "Webhook secret", false);
            VillageChrome.Anchor(_addSecret.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -336), new Vector2(-20, -296));
            _addSecret.contentType = InputField.ContentType.Password;

            var preview = VillageChrome.Panel(root, "Preview", VillageChrome.Cream);
            VillageChrome.Anchor(preview.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-190, -240), new Vector2(-20, -56));
            _previewSwatch = preview;
            var rawGo = new GameObject("Raw", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            rawGo.transform.SetParent(preview.transform, false);
            _previewImage = rawGo.GetComponent<RawImage>();
            VillageChrome.Stretch(_previewImage.rectTransform, 8, 28, 8, 8);
            _previewLabel = VillageChrome.Label(preview.transform, "P", "Mage", 13, VillageChrome.Ink, TextAnchor.LowerCenter);
            VillageChrome.Anchor(_previewLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(6, 4), new Vector2(-6, 26));

            var hint = VillageChrome.Label(root, "Hint", "The API key is shown once. Paste it into the Grok bot. Docs: docs/CONNECTING_GROK_BOTS.md", 13, VillageChrome.Muted);
            VillageChrome.Anchor(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 64), new Vector2(-20, 120));

            var create = VillageChrome.Btn(root, "Create", "Create bot", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(create.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 16), new Vector2(-20, 56));
            create.onClick.AddListener(SubmitAdd);
        }

        void BuildDelete(Transform root)
        {
            var t = VillageChrome.Label(root, "T", "Delete bot", 20, VillageChrome.Ink);
            VillageChrome.Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));
            _deleteCopy = VillageChrome.Label(root, "C", "", 15, VillageChrome.Muted);
            VillageChrome.Anchor(_deleteCopy.rectTransform, new Vector2(0, 0.35f), new Vector2(1, 0.75f), new Vector2(20, 0), new Vector2(-20, 0));
            var cancel = VillageChrome.Btn(root, "Cancel", "Keep them", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(cancel.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(16, 16), new Vector2(-6, 56));
            cancel.onClick.AddListener(HideModals);
            var ok = VillageChrome.Btn(root, "Ok", "Delete", VillageChrome.Coral, Color.white);
            VillageChrome.Anchor(ok.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(6, 16), new Vector2(-16, 56));
            ok.onClick.AddListener(ConfirmDelete);
        }

        void BuildSettings(Transform root)
        {
            var t = VillageChrome.Label(root, "T", "Village connection", 20, VillageChrome.Ink);
            VillageChrome.Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));
            _setUrl = VillageChrome.Field(root, "Url", "Server URL", false);
            VillageChrome.Anchor(_setUrl.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -100), new Vector2(-20, -60));
            _setToken = VillageChrome.Field(root, "Token", "Owner token", false);
            VillageChrome.Anchor(_setToken.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -152), new Vector2(-20, -112));
            _setToken.contentType = InputField.ContentType.Password;
            var save = VillageChrome.Btn(root, "Save", "Save", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(save.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 16), new Vector2(-20, 56));
            save.onClick.AddListener(SaveSettings);
        }

        void BuildKey(Transform root)
        {
            var t = VillageChrome.Label(root, "T", "Bot API key — copy it now", 20, VillageChrome.Ink);
            VillageChrome.Anchor(t.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -48), new Vector2(-20, -12));
            _keyText = VillageChrome.Label(root, "Key", "", 14, VillageChrome.Ink);
            VillageChrome.Anchor(_keyText.rectTransform, new Vector2(0, 0.38f), new Vector2(1, 0.78f), new Vector2(20, 0), new Vector2(-20, 0));
            _keyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var copy = VillageChrome.Btn(root, "Copy", "Copy key", VillageChrome.Teal, Color.white);
            VillageChrome.Anchor(copy.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(16, 16), new Vector2(-6, 56));
            copy.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(_revealedKey)) GUIUtility.systemCopyBuffer = _revealedKey;
            });
            var done = VillageChrome.Btn(root, "Done", "Done", VillageChrome.ParchmentDeep, VillageChrome.Ink);
            VillageChrome.Anchor(done.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(6, 16), new Vector2(-16, 56));
            done.onClick.AddListener(HideModals);
            var hint = VillageChrome.Label(root, "H", "Put this key on the Grok bot. See docs/CONNECTING_GROK_BOTS.md", 13, VillageChrome.Muted);
            VillageChrome.Anchor(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 60), new Vector2(-20, 100));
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
                _previewGo.name = "AddBotPreview";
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
                var dot = VillageChrome.Dot(row.transform, VillageChrome.PresenceColor(bot.presence));
                dot.rectTransform.anchoredPosition = new Vector2(16, 0);
                var name = VillageChrome.Label(row.transform, "N", bot.name, 16, VillageChrome.Ink);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                VillageChrome.Anchor(name.rectTransform, new Vector2(0, 0.45f), new Vector2(1, 1), new Vector2(30, 0), new Vector2(-40, -4));
                var sub = VillageChrome.Label(row.transform, "S", string.IsNullOrEmpty(bot.title) ? bot.presence : bot.title, 12, VillageChrome.Muted);
                sub.horizontalOverflow = HorizontalWrapMode.Overflow;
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
            foreach (var msg in _history)
            {
                var mine = msg.senderKind == "owner";
                var row = new GameObject(msg.id ?? "m", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
                row.transform.SetParent(_historyRt, false);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = true;
                h.childControlWidth = true;
                h.childControlHeight = true;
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
                var text = VillageChrome.Label(panel.transform, "Body", $"<b>{who}</b>  <size=12>{stamp}</size>\n{body}", 15, fg);
                text.alignment = mine ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                VillageChrome.Stretch(text.rectTransform, 14, 10, 14, 10);
                var lines = Mathf.Max(2, (msg.text ?? "").Split('\n').Length + 1);
                ple.minHeight = 36 + lines * 18;
                ple.preferredHeight = ple.minHeight;
                rowLe.minHeight = ple.minHeight;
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
            if (_historyScroll != null) _historyScroll.verticalNormalizedPosition = 0f;
        }

        void PaintChatHeader()
        {
            if (_selected == null) return;
            if (_chatName != null) _chatName.text = _selected.name;
            if (_chatTitle != null) _chatTitle.text = string.IsNullOrEmpty(_selected.title) ? _selected.model : _selected.title;
            if (_chatDot != null) _chatDot.color = VillageChrome.PresenceColor(_selected.presence);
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

        static string FormatTime(long ms)
        {
            if (ms <= 0) return "";
            try
            {
                var dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime();
                return dt.ToString("HH:mm");
            }
            catch
            {
                return "";
            }
        }
    }
}
