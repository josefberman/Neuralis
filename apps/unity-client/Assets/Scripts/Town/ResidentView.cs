using System.Collections.Generic;
using UnityEngine;

namespace Neuralis
{
    public class ResidentView : MonoBehaviour
    {
        [Tooltip("KayKit adventurers are dungeon-scale; ~0.35–0.45 reads as 1/3 of a 2-storey house.")]
        public float residentScale = 0.42f;
        public GameObject[] characterPrefabs;
        public Font labelFont;

        readonly Dictionary<string, ResidentActor> _actors = new();
        Transform _root;

        public void Sync(WorldSnapshot world, Camera cam)
        {
            if (world?.residents == null) return;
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

        ResidentActor Spawn(Resident r)
        {
            GameObject go;
            var prefab = PickPrefab(r.id);
            if (prefab != null)
            {
                go = Instantiate(prefab, TownCoords.ResidentWorld(r.position), Quaternion.identity, _root);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.transform.SetParent(_root, false);
                go.transform.position = TownCoords.ResidentWorld(r.position);
                go.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
                {
                    color = TownCoords.ParseHex(r.color, Color.magenta)
                };
            }

            go.name = r.name;
            go.transform.localScale = Vector3.one * residentScale;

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

            return new ResidentActor { go = go, label = labelGo };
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
