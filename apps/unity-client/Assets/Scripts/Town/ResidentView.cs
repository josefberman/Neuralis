using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Neuralis
{
    public class ResidentView : MonoBehaviour
    {
        [Tooltip("World height of a standing resident, in metres.")]
        public float residentHeight = 1.72f;
        public GameObject[] characterPrefabs;
        public Font labelFont;

        readonly Dictionary<string, ResidentActor> _actors = new();
        Transform _root;
        bool _wired;
        Camera _billboardCam;

        public void Sync(WorldSnapshot world, Camera cam)
        {
            if (cam != null) _billboardCam = cam;
            if (world?.residents == null) return;
            WirePrefabs();
            if (_root == null) _root = new GameObject("Residents").transform;

            var seen = new HashSet<string>();
            foreach (var r in world.residents)
            {
                if (r == null) continue;
                seen.Add(r.id);
                if (r.activity == "sleeping" || !string.IsNullOrEmpty(r.insidePlaceId))
                {
                    if (_actors.TryGetValue(r.id, out var hidden)) hidden.go.SetActive(false);
                    continue;
                }

                if (!_actors.TryGetValue(r.id, out var actor))
                {
                    actor = Spawn(r);
                    _actors[r.id] = actor;
                }

                actor.go.SetActive(true);
                actor.SetNameTag(r.name);
                var dest = TownCoords.ResidentWorld(r.position);
                dest.y = actor.go.transform.position.y;
                var wantRot = Quaternion.Euler(0f, r.heading * Mathf.Rad2Deg, 0f);
                if (Application.isPlaying)
                {
                    actor.go.transform.position = Vector3.Lerp(actor.go.transform.position, dest, 0.35f);
                    actor.go.transform.rotation = Quaternion.Slerp(actor.go.transform.rotation, wantRot, 0.25f);
                }
                else
                {
                    actor.go.transform.position = dest;
                    actor.go.transform.rotation = wantRot;
                }
                if (r.thinking) actor.SetSpeech(string.IsNullOrEmpty(r.thinkingStatus) ? "…" : TruncateStatus(r.thinkingStatus));
                if (actor.animator != null)
                {
                    var walking = r.activity == "walking";
                    actor.walking = walking;
                    actor.animator.speed = walking ? 1f : 0.9f;
                    PlayClip(actor.animator, walking ? "Walk" : "Idle");
                }
            }

            var drop = new List<string>();
            foreach (var kv in _actors)
            {
                if (seen.Contains(kv.Key)) continue;
                kv.Value.DestroySpeech();
                if (Application.isPlaying) Destroy(kv.Value.go);
                else DestroyImmediate(kv.Value.go);
                drop.Add(kv.Key);
            }
            foreach (var id in drop) _actors.Remove(id);
        }

        public void ShowSpeech(string residentId, string text)
        {
            if (!_actors.TryGetValue(residentId, out var actor)) return;
            actor.SetSpeech(text);
        }

        public bool TryPick(Ray ray, out string id)
        {
            id = null;
            if (!Physics.Raycast(ray, out var hit, 400f)) return false;
            var t = hit.collider != null ? hit.collider.transform : null;
            while (t != null)
            {
                foreach (var kv in _actors)
                {
                    if (kv.Value.go == t.gameObject)
                    {
                        id = kv.Key;
                        return true;
                    }
                }
                t = t.parent;
            }
            return false;
        }

        public Vector3 WorldPosition(string id)
        {
            return _actors.TryGetValue(id, out var a) && a.go != null ? a.go.transform.position : Vector3.zero;
        }

        public void SetSelected(string id)
        {
            foreach (var kv in _actors) kv.Value.SetRing(kv.Key == id);
        }

        public void SetThinking(string id, bool on, string status)
        {
            if (!_actors.TryGetValue(id, out var actor)) return;
            actor.thinking = on;
            if (on) actor.SetSpeech(string.IsNullOrEmpty(status) ? "…" : TruncateStatus(status));
        }

        public void FadeOut(string id)
        {
            if (!_actors.TryGetValue(id, out var actor) || actor.go == null) return;
            actor.fading = true;
            actor.fadeT = 0f;
        }

        static string TruncateStatus(string s)
        {
            s = s.Replace("\n", " ");
            return s.Length <= 48 ? s : s.Substring(0, 47) + "…";
        }

        public void SampleNow(float seconds)
        {
            foreach (var a in _actors.Values)
            {
                if (a.animator != null) a.animator.Update(seconds);
                if (a.clip != null)
                {
                    var t = a.walking ? 0.28f : 0.05f;
                    if (a.clip.length > 0.01f)
                        t = a.walking ? a.clip.length * 0.32f : Mathf.Min(0.08f, a.clip.length * 0.12f);
                    a.clip.SampleAnimation(a.go, t);
                }
                GroundFeet(a.go);
                a.Tick(_billboardCam != null ? _billboardCam : Camera.main);
            }
        }

        void WirePrefabs()
        {
            if (_wired) return;
            _wired = true;
            if (characterPrefabs != null && characterPrefabs.Length > 0) return;
            var list = new List<GameObject>();
            foreach (var name in new[] { "Knight", "Barbarian", "Rogue" })
            {
                var go = VendorLoader.Model(name + ".glb") ?? VendorLoader.Model(name);
                if (go != null) list.Add(go);
            }
            characterPrefabs = list.ToArray();
        }

        ResidentActor Spawn(Resident r)
        {
            var prefab = PickPrefab(r);
            GameObject go;
            AnimationClip poseClip = null;
            if (prefab != null)
            {
                var spawnRot = Quaternion.Euler(0f, r.heading * Mathf.Rad2Deg, 0f);
                go = Instantiate(prefab, TownCoords.ResidentWorld(r.position), spawnRot, _root);
                VillageLook.EnableShadows(go);
                BindAdventurerLit(go, TownCoords.ParseHex(r.color, new Color(0.85f, 0.45f, 0.42f)), prefab.name);
                StripWeapons(go);
                var anim = go.GetComponentInChildren<Animator>();
                var want = r.activity == "walking" ? "Walk" : "Idle";
                PlayClip(anim, want);
                poseClip = FindAdventurerClip(want);
                if (poseClip != null)
                    poseClip.SampleAnimation(go, want == "Walk" ? 0.28f : 0.05f);
                FitGrounded(go, residentHeight);
                AttachAccent(go, TownCoords.ParseHex(r.color, new Color(0.85f, 0.45f, 0.42f)));
            }
            else
            {
                var color = TownCoords.ParseHex(r.color, new Color(0.55f, 0.62f, 0.85f));
                go = StylizedKit.Humanoid(_root, TownCoords.ResidentWorld(r.position), color, r.name);
                FitGrounded(go, residentHeight);
            }

            go.name = r.name;
            EnsureCollider(go);
            var actor = new ResidentActor
            {
                go = go,
                animator = go.GetComponentInChildren<Animator>(),
                clip = poseClip,
                walking = r.activity == "walking",
            };
            actor.EnsureRing();
            actor.SetNameTag(r.name);
            return actor;
        }

        static void EnsureCollider(GameObject go)
        {
            if (go.GetComponent<CapsuleCollider>() != null) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = go.transform.InverseTransformPoint(b.center);
            var scaleY = Mathf.Max(0.01f, go.transform.lossyScale.y);
            var scaleX = Mathf.Max(0.01f, go.transform.lossyScale.x);
            col.height = Mathf.Max(0.8f, b.size.y / scaleY);
            col.radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) / scaleX, 0.18f, 0.55f);
        }

        static void FitGrounded(GameObject go, float targetHeight)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            if (b.size.y > 0.05f)
                go.transform.localScale *= targetHeight / b.size.y;
            rs = go.GetComponentsInChildren<Renderer>();
            b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            GroundFeet(go);
        }

        static void GroundFeet(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            var p = go.transform.position;
            p.y += -b.min.y;
            go.transform.position = p;
        }

        static void BindAdventurerLit(GameObject go, Color accent, string prefabName)
        {
            var n = ((prefabName ?? go.name) + " " + go.name).ToLowerInvariant();
            var tex = FindAdventurerTexture(n) ?? GrabImportedTexture(go);
            if (n.Contains("knight") && tex is Texture2D knightTex)
                tex = LiftDarkMetal(knightTex);
            var shader = ShaderLib.UnlitTexture ?? ShaderLib.Unlit ?? ShaderLib.Lit;
            var mat = ShaderLib.Create(shader, Color.white);
            if (mat == null) return;
            var lift = Color.white;
            if (tex == null)
            {
                lift = n.Contains("knight") ? new Color(0.72f, 0.68f, 0.58f, 1f)
                    : n.Contains("barb") ? new Color(0.62f, 0.42f, 0.28f, 1f)
                    : n.Contains("mage") ? new Color(0.38f, 0.48f, 0.78f, 1f)
                    : new Color(0.28f, 0.52f, 0.38f, 1f);
            }
            mat.SetColor("_BaseColor", lift);
            mat.color = lift;
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.18f);
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_ON");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = false;
            }
        }

        static void AttachAccent(GameObject go, Color accent)
        {
            if (go.transform.Find("AccentCape") != null) return;
            var mat = VillageLook.UnlitAccent(accent);
            var cape = VillageLook.Box("AccentCape", new Vector3(0.58f, 0.82f, 0.06f), mat, go.transform, new Vector3(0f, 0.96f, -0.24f));
            cape.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            VillageLook.NoShadow(cape);
            var tabard = VillageLook.Box("AccentTabard", new Vector3(0.30f, 0.52f, 0.06f), mat, go.transform, new Vector3(0f, 0.86f, 0.18f));
            VillageLook.NoShadow(tabard);
        }

        static Texture GrabImportedTexture(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null) continue;
                if (m.mainTexture != null) return m.mainTexture;
                if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) return m.GetTexture("_BaseMap");
                if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) return m.GetTexture("_MainTex");
            }
            return null;
        }

        static Texture2D LiftDarkMetal(Texture2D src)
        {
            var readable = BlitReadable(src);
            if (readable == null) return src;
            var px = readable.GetPixels();
            for (var i = 0; i < px.Length; i++)
            {
                var c = px[i];
                var lum = c.r * 0.3f + c.g * 0.5f + c.b * 0.2f;
                if (lum < 0.45f)
                {
                    var t = (0.45f - lum) / 0.45f;
                    c = Color.Lerp(c, new Color(0.70f, 0.66f, 0.58f, c.a), t * 0.92f);
                }
                px[i] = c;
            }
            readable.SetPixels(px);
            readable.Apply(false, false);
            return readable;
        }

        static Texture2D BlitReadable(Texture src)
        {
            if (src == null) return null;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        static Texture2D FindAdventurerTexture(string prefabName)
        {
            var n = prefabName.ToLowerInvariant();
            var want = n.Contains("mage") ? "mage_texture"
                : n.Contains("rogue") ? "rogue_texture"
                : n.Contains("barb") ? "barbarian_texture"
                : n.Contains("knight") ? "knight_texture"
                : null;
            if (want == null) return null;
            var files = new[]
            {
                $"Assets/Vendor/KayKitAdventurers/Textures/{want}.png",
                $"Assets/Vendor/KayKitAdventurers/GLTF/{want}.png",
            };
#if UNITY_EDITOR
            foreach (var p in files)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex != null) return tex;
            }
            foreach (var guid in AssetDatabase.FindAssets(want + " t:Texture2D"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.IndexOf("KayKitAdventurers", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) return tex;
            }
#endif
            return null;
        }

        static void StripWeapons(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var n = t.name.ToLowerInvariant();
                if (n.Contains("sword") || n.Contains("bow") || n.Contains("crossbow") || n.Contains("axe")
                    || n.Contains("shield") || n.Contains("weapon") || n.Contains("quiver") || n.Contains("arrow")
                    || n.Contains("dagger") || n.Contains("spear") || n.Contains("hammer") || n.Contains("staff")
                    || n.Contains("mace") || n.Contains("wand") || n.Contains("scabbard") || n.Contains("knife")
                    || n.Contains("mug") || n.Contains("spellbook") || n.Contains("throwable") || n.Contains("offhand")
                    || n.StartsWith("1h_") || n.StartsWith("2h_") || n.Contains("1h_") || n.Contains("2h_"))
                    t.gameObject.SetActive(false);
            }
        }

        static AnimationClip FindAdventurerClip(string want)
        {
#if UNITY_EDITOR
            var prefer = want == "Walk"
                ? new[] { "Walking_A", "Walking_B", "Walking_C", "Running_A" }
                : new[] { "Idle_A", "Idle_B", "Unarmed_Idle", "Looking_Around", "Talking_A", "Idle" };
            AnimationClip fallback = null;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.IndexOf("KayKitAdventurers", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is not AnimationClip clip || clip.name.StartsWith("__preview", System.StringComparison.Ordinal))
                        continue;
                    foreach (var name in prefer)
                    {
                        if (string.Equals(clip.name, name, System.StringComparison.OrdinalIgnoreCase))
                            return clip;
                    }
                    var n = clip.name.ToLowerInvariant();
                    if (n.Contains("attack") || n.Contains("t-pose") || n.Contains("death") || n.Contains("2h_"))
                        continue;
                    if (fallback == null && ((want == "Walk" && n.Contains("walk")) || (want != "Walk" && n == "idle")))
                        fallback = clip;
                }
            }
            return fallback;
#endif
            return null;
        }

        static void PlayClip(Animator anim, string want)
        {
            if (anim == null) return;
            if (anim.runtimeAnimatorController == null)
            {
                anim.enabled = true;
                return;
            }
            var clips = anim.runtimeAnimatorController.animationClips;
            if (clips == null) return;
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                if (clip.name.IndexOf(want, System.StringComparison.OrdinalIgnoreCase) < 0
                    && !(want == "Idle" && clip.name.IndexOf("idle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    && !(want == "Walk" && (clip.name.IndexOf("walk", System.StringComparison.OrdinalIgnoreCase) >= 0
                                            || clip.name.IndexOf("run", System.StringComparison.OrdinalIgnoreCase) >= 0)))
                    continue;
                anim.Play(clip.name, 0, 0.15f);
                return;
            }
            anim.Play(0, 0, 0.2f);
        }

        GameObject PickPrefab(Resident r)
        {
            if (characterPrefabs == null || characterPrefabs.Length == 0) return null;
            if (!string.IsNullOrEmpty(r.model))
            {
                foreach (var p in characterPrefabs)
                {
                    if (p != null && p.name.IndexOf(r.model, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return p;
                }
                var extra = VendorLoader.Model(r.model + ".glb") ?? VendorLoader.Model(r.model);
                if (extra != null) return extra;
            }
            var i = Mathf.Abs((r.id ?? r.name ?? "").GetHashCode()) % characterPrefabs.Length;
            return characterPrefabs[i];
        }

        class ResidentActor
        {
            public GameObject go;
            public Animator animator;
            public AnimationClip clip;
            public bool walking;
            public bool thinking;
            public bool fading;
            public float fadeT;
            GameObject _speech;
            GameObject _ring;
            GameObject _nameTag;
            float _until;
            Vector3 _baseScale;

            public void EnsureRing()
            {
                if (_ring != null || go == null) return;
                _baseScale = go.transform.localScale;
                _ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _ring.name = "SelectRing";
                _ring.transform.SetParent(go.transform, false);
                _ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                _ring.transform.localScale = new Vector3(1.15f, 0.025f, 1.15f);
                var col = _ring.GetComponent<Collider>();
                if (col != null) col.enabled = false;
                var mat = ShaderLib.Create(ShaderLib.Unlit, Color.white);
                if (mat == null) return;
                var coral = new Color(0.86f, 0.42f, 0.48f, 0.95f);
                mat.color = coral;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", coral);
                _ring.GetComponent<Renderer>().sharedMaterial = mat;
                _ring.SetActive(false);
            }

            public void SetRing(bool on)
            {
                EnsureRing();
                if (_ring != null) _ring.SetActive(on);
            }

            public void SetNameTag(string name)
            {
                if (go == null || string.IsNullOrEmpty(name)) return;
                if (_nameTag == null)
                {
                    _nameTag = new GameObject("NameTag", typeof(RectTransform), typeof(Canvas));
                    _nameTag.transform.SetParent(go.transform, false);
                    var canvas = _nameTag.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.WorldSpace;
                    canvas.overrideSorting = false;
                    canvas.sortingOrder = 8;
                    var rt = _nameTag.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(140f, 28f);
                    rt.localPosition = new Vector3(0f, 2.05f, 0f);
                    rt.localScale = Vector3.one * 0.012f;
                    var img = _nameTag.AddComponent<Image>();
                    img.sprite = VillageChrome.Round(true);
                    img.type = Image.Type.Sliced;
                    img.color = new Color(0.10f, 0.08f, 0.12f, 0.78f);
                    img.raycastTarget = false;
                    var label = VillageChrome.Label(_nameTag.transform, "N", name, 14, Color.white, TextAnchor.MiddleCenter);
                    VillageChrome.Stretch(label.rectTransform, 6, 2, 6, 2);
                    label.enableWordWrapping = false;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                }
                else
                {
                    var body = _nameTag.GetComponentInChildren<TMP_Text>();
                    if (body != null) body.text = name;
                }
                _nameTag.SetActive(go.activeSelf);
            }

            public void SetSpeech(string text)
            {
                if (_speech == null)
                {
                    _speech = new GameObject("Speech", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                    var canvas = _speech.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.WorldSpace;
                    canvas.overrideSorting = false;
                    canvas.sortingOrder = 12;
                    var rt = _speech.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(210f, 72f);
                    rt.localScale = Vector3.one * 0.01f;
                    var ray = _speech.GetComponent<GraphicRaycaster>();
                    if (ray != null) ray.enabled = false;
                    var group = _speech.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    var img = _speech.AddComponent<Image>();
                    img.sprite = VillageChrome.Round(true);
                    img.type = Image.Type.Sliced;
                    img.color = new Color(1f, 0.98f, 0.94f, 0.96f);
                    img.raycastTarget = false;
                    var labelGo = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI));
                    labelGo.transform.SetParent(_speech.transform, false);
                    var lrt = labelGo.GetComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(12f, 8f);
                    lrt.offsetMax = new Vector2(-12f, -8f);
                    var label = labelGo.GetComponent<TextMeshProUGUI>();
                    var speechFont = VillageChrome.TmpFont();
                    if (speechFont != null) label.font = speechFont;
                    label.fontSize = 18;
                    label.enableAutoSizing = false;
                    label.color = new Color(0.22f, 0.16f, 0.12f);
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableWordWrapping = true;
                    label.overflowMode = TextOverflowModes.Truncate;
                    label.raycastTarget = false;
                    label.extraPadding = true;
                }
                var body = _speech.GetComponentInChildren<TMP_Text>();
                if (body != null) body.text = TwoLine(text);
                var cg = _speech.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                _speech.SetActive(true);
                _until = Time.unscaledTime + (thinking ? 12f : 4.5f);
                PlaceSpeech(null);
            }

            public void Tick(Camera cam)
            {
                if (_nameTag != null && _nameTag.activeSelf && cam != null)
                {
                    var p = _nameTag.transform.position;
                    var to = p - cam.transform.position;
                    if (to.sqrMagnitude > 0.01f)
                        _nameTag.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
                }
                PlaceSpeech(cam);
                if (_speech != null && _speech.activeSelf && !thinking && Time.unscaledTime > _until)
                {
                    var cg = _speech.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.alpha = Mathf.MoveTowards(cg.alpha, 0f, Time.unscaledDeltaTime * 1.6f);
                        if (cg.alpha <= 0.02f) _speech.SetActive(false);
                    }
                    else _speech.SetActive(false);
                }
                if (fading && go != null)
                {
                    fadeT += Time.deltaTime * 1.4f;
                    var k = Mathf.Clamp01(1f - fadeT);
                    go.transform.localScale = _baseScale * k;
                    if (fadeT >= 1f)
                    {
                        go.SetActive(false);
                        DestroySpeech();
                    }
                }
            }

            public void DestroySpeech()
            {
                if (_speech == null) return;
                if (Application.isPlaying) Object.Destroy(_speech);
                else Object.DestroyImmediate(_speech);
                _speech = null;
            }

            void PlaceSpeech(Camera cam)
            {
                if (_speech == null || go == null || !_speech.activeSelf) return;
                var head = go.transform.position + Vector3.up * 2.15f;
                if (cam != null)
                {
                    var toCam = cam.transform.position - head;
                    if (toCam.sqrMagnitude > 0.01f)
                    {
                        head += toCam.normalized * 0.45f;
                        _speech.transform.rotation = Quaternion.LookRotation(head - cam.transform.position, Vector3.up);
                    }
                }
                _speech.transform.position = head;
            }

            static string TwoLine(string text)
            {
                if (string.IsNullOrEmpty(text)) return "";
                text = text.Replace("\r", "").Trim();
                var parts = text.Split('\n');
                string Clip(string s)
                {
                    s = s.Trim();
                    return s.Length <= 42 ? s : s.Substring(0, 40) + "…";
                }
                var a = Clip(parts[0]);
                if (parts.Length == 1) return a;
                return a + "\n" + Clip(parts[1]);
            }
        }

        void Update()
        {
            var drop = new List<string>();
            foreach (var kv in _actors)
            {
                kv.Value.Tick(_billboardCam != null ? _billboardCam : Camera.main);
                if (kv.Value.fading && kv.Value.fadeT >= 1f) drop.Add(kv.Key);
            }
            foreach (var id in drop)
            {
                if (_actors.TryGetValue(id, out var a) && a.go != null)
                {
                    a.DestroySpeech();
                    if (Application.isPlaying) Destroy(a.go);
                    else DestroyImmediate(a.go);
                }
                _actors.Remove(id);
            }
        }
    }
}
