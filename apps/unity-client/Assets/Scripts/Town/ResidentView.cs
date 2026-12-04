using System.Collections.Generic;
using UnityEngine;

namespace Neuralis
{
    public class ResidentView : MonoBehaviour
    {
        [Tooltip("KayKit adventurers are dungeon-scale; ~0.35–0.45 reads as 1/3 of a 2-storey house.")]
        public float residentScale = 0.22f;
        public float proceduralScale = 0.48f;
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
                actor.go.transform.position = Vector3.Lerp(actor.go.transform.position, dest, 0.35f);
                actor.go.transform.rotation = Quaternion.Slerp(
                    actor.go.transform.rotation,
                    Quaternion.Euler(0f, r.heading * Mathf.Rad2Deg, 0f),
                    0.25f);
                if (actor.walk != null) actor.walk.walking = r.activity == "walking";
                if (actor.animator != null)
                {
                    var walking = r.activity == "walking";
                    actor.animator.speed = walking ? 1f : 0.85f;
                }
                if (actor.label != null && cam != null)
                    actor.label.transform.rotation = cam.transform.rotation;
            }

            var drop = new List<string>();
            foreach (var kv in _actors)
            {
                if (seen.Contains(kv.Key)) continue;
                Destroy(kv.Value.go);
                drop.Add(kv.Key);
            }
            foreach (var id in drop) _actors.Remove(id);
        }

        public void ShowSpeech(string residentId, string text)
        {
            if (!_actors.TryGetValue(residentId, out var actor)) return;
            actor.SetSpeech(text);
        }

        void WirePrefabs()
        {
            if (_wired) return;
            _wired = true;
            if (characterPrefabs != null && characterPrefabs.Length > 0) return;
            var list = new List<GameObject>();
            foreach (var name in new[] { "Mage" })
            {
                var go = VendorLoader.Model(name + ".glb") ?? VendorLoader.Model(name);
                if (go != null) list.Add(go);
            }
            characterPrefabs = list.ToArray();
        }

        ResidentActor Spawn(Resident r)
        {
            GameObject go;
            var prefab = PickPrefab(r.id);
            var color = TownCoords.ParseHex(r.color, Color.magenta);
            var useHero = prefab != null && Mathf.Abs(r.id.GetHashCode()) % 2 == 0;
            if (useHero)
            {
                go = Instantiate(prefab, TownCoords.ResidentWorld(r.position), Quaternion.identity, _root);
                go.transform.localScale = Vector3.one * residentScale;
                VillageLook.EnableShadows(go);
                StripWeapons(go);
                var anim = go.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    foreach (var clip in new[] { "Idle", "idle", "Idle_A", "Walking", "Walk" })
                    {
                        if (HasState(anim, clip))
                        {
                            anim.Play(clip);
                            break;
                        }
                    }
                }
            }
            else
            {
                go = StylizedKit.Humanoid(_root, TownCoords.ResidentWorld(r.position), color, r.name);
                go.transform.localScale = Vector3.one * proceduralScale;
            }

            go.name = r.name;

            var labelGo = new GameObject("Name");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var text = labelGo.AddComponent<TextMesh>();
            text.text = r.name;
            text.fontSize = 32;
            text.characterSize = 0.12f;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(0.16f, 0.14f, 0.22f);
            if (labelFont != null) text.font = labelFont;

            return new ResidentActor
            {
                go = go,
                label = labelGo,
                walk = go.GetComponent<WalkCycle>(),
                animator = go.GetComponentInChildren<Animator>(),
            };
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
                    || n.Contains("mace") || n.Contains("wand"))
                    t.gameObject.SetActive(false);
            }
        }

        static bool HasState(Animator anim, string name)
        {
            if (anim.runtimeAnimatorController == null) return false;
            foreach (var clip in anim.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        GameObject PickPrefab(string id)
        {
            if (characterPrefabs == null || characterPrefabs.Length == 0) return null;
            var i = Mathf.Abs(id.GetHashCode()) % characterPrefabs.Length;
            return characterPrefabs[i];
        }

        class ResidentActor
        {
            public GameObject go;
            public GameObject label;
            public WalkCycle walk;
            public Animator animator;
            GameObject _speech;
            float _until;

            public void SetSpeech(string text)
            {
                if (_speech == null)
                {
                    _speech = new GameObject("Speech");
                    _speech.transform.SetParent(go.transform, false);
                    _speech.transform.localPosition = new Vector3(0f, 3.1f, 0f);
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
