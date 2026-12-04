using System.Collections.Generic;
using UnityEngine;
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

        public void Sync(WorldSnapshot world, Camera cam)
        {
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
                var dest = TownCoords.ResidentWorld(r.position);
                dest.y = actor.go.transform.position.y;
                actor.go.transform.position = Vector3.Lerp(actor.go.transform.position, dest, 0.35f);
                actor.go.transform.rotation = Quaternion.Slerp(
                    actor.go.transform.rotation,
                    Quaternion.Euler(0f, r.heading * Mathf.Rad2Deg, 0f),
                    0.25f);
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
            }
        }

        void WirePrefabs()
        {
            if (_wired) return;
            _wired = true;
            if (characterPrefabs != null && characterPrefabs.Length > 0) return;
            var list = new List<GameObject>();
            foreach (var name in new[] { "Knight", "Barbarian", "Rogue", "Rogue_Hooded" })
            {
                var go = VendorLoader.Model(name + ".glb") ?? VendorLoader.Model(name);
                if (go != null) list.Add(go);
            }
            characterPrefabs = list.ToArray();
        }

        ResidentActor Spawn(Resident r)
        {
            var prefab = PickPrefab(r.id);
            GameObject go;
            AnimationClip poseClip = null;
            if (prefab != null)
            {
                go = Instantiate(prefab, TownCoords.ResidentWorld(r.position), Quaternion.identity, _root);
                VillageLook.EnableShadows(go);
                BindAdventurerLit(go, TownCoords.ParseHex(r.color, new Color(0.85f, 0.45f, 0.42f)));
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
            return new ResidentActor
            {
                go = go,
                animator = go.GetComponentInChildren<Animator>(),
                clip = poseClip,
                walking = r.activity == "walking",
            };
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

        static void BindAdventurerLit(GameObject go, Color accent)
        {
            var tex = FindAdventurerTexture(go.name);
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            var n = go.name.ToLowerInvariant();
            var lift = n.Contains("knight") ? new Color(2.05f, 1.72f, 1.42f, 1f)
                : n.Contains("barb") ? new Color(1.85f, 1.62f, 1.42f, 1f)
                : new Color(1.78f, 1.58f, 1.62f, 1f);
            mat.SetColor("_BaseColor", lift);
            mat.color = lift;
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                mat.mainTexture = tex;
                mat.SetTexture("_BaseMap", tex);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
            mat.DisableKeyword("_SPECULARHIGHLIGHTS_ON");
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.white * 0.12f);
                mat.EnableKeyword("_EMISSION");
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = false;
            }
        }

        static void AttachAccent(GameObject go, Color accent)
        {
            if (go.transform.Find("AccentSash") != null) return;
            var mat = VillageLook.UnlitAccent(accent);
            var sash = VillageLook.Box("AccentSash", new Vector3(0.38f, 0.12f, 0.46f), mat, go.transform, new Vector3(0f, 1.02f, 0.02f));
            sash.transform.localRotation = Quaternion.Euler(8f, 0f, -12f);
            var cape = VillageLook.Box("AccentCape", new Vector3(0.34f, 0.58f, 0.06f), mat, go.transform, new Vector3(0f, 0.92f, -0.18f));
            cape.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        }

        static Texture2D FindAdventurerTexture(string prefabName)
        {
#if UNITY_EDITOR
            var n = prefabName.ToLowerInvariant();
            var want = n.Contains("mage") ? "mage_texture"
                : n.Contains("rogue") ? "rogue_texture"
                : n.Contains("barb") ? "barbarian_texture"
                : n.Contains("knight") ? "knight_texture"
                : "knight_texture";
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
            foreach (var clip in anim.runtimeAnimatorController.animationClips)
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

        int _spawn;

        GameObject PickPrefab(string id)
        {
            if (characterPrefabs == null || characterPrefabs.Length == 0) return null;
            var i = _spawn++ % characterPrefabs.Length;
            return characterPrefabs[i];
        }

        class ResidentActor
        {
            public GameObject go;
            public Animator animator;
            public AnimationClip clip;
            public bool walking;
            GameObject _speech;
            float _until;

            public void SetSpeech(string text)
            {
                if (_speech == null)
                {
                    _speech = new GameObject("Speech");
                    _speech.transform.SetParent(go.transform, false);
                    _speech.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                    var tm = _speech.AddComponent<TextMesh>();
                    tm.fontSize = 28;
                    tm.characterSize = 0.1f;
                    tm.anchor = TextAnchor.LowerCenter;
                    tm.color = new Color(0.2f, 0.18f, 0.28f);
                }
                _speech.GetComponent<TextMesh>().text = text;
                _speech.SetActive(true);
                _until = Time.unscaledTime + 4.5f;
            }

            public void Tick()
            {
                if (_speech != null && Time.unscaledTime > _until) _speech.SetActive(false);
            }
        }

        void Update()
        {
            foreach (var a in _actors.Values) a.Tick();
        }
    }
}
