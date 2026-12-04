using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Neuralis
{
    /// <summary>
    /// Resolves CC0 meshes from Assets/Vendor after import. Editor-only lookup
    /// falls back to Resources so Play Mode and CaptureShots can auto-wire.
    /// </summary>
    public static class VendorLoader
    {
        public static GameObject Model(params string[] mustContain)
        {
            if (mustContain == null || mustContain.Length == 0) return null;
#if UNITY_EDITOR
            var key = Path.GetFileNameWithoutExtension(mustContain[0]);
            foreach (var guid in AssetDatabase.FindAssets(key))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/")) continue;
                if (!EndsWithModel(path)) continue;
                var ok = true;
                foreach (var part in mustContain)
                {
                    if (path.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        ok = false;
                        break;
                    }
                }
                if (!ok) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null) return go;
            }
#endif
            return Resources.Load<GameObject>(mustContain[0]);
        }

        public static GameObject Instantiate(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent, float scale, string name)
        {
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, pos, rot, parent);
            go.name = name;
            go.transform.localScale = Vector3.one * scale;
            EnableShadowsAndStripHex(go);
            return go;
        }

        public static void EnableShadowsAndStripHex(GameObject go)
        {
            VillageLook.EnableShadows(go);
            StripHexTile(go);
        }

        static void StripHexTile(GameObject go)
        {
            var drop = new List<GameObject>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var n = t.name.ToLowerInvariant();
                if (n.Contains("hex") || n.Contains("tile_base") || n.Contains("base_tile"))
                    drop.Add(t.gameObject);
            }
            foreach (var d in drop)
            {
                if (Application.isPlaying) Object.Destroy(d);
                else Object.DestroyImmediate(d);
            }
        }

        static bool EndsWithModel(string path)
        {
            var p = path.ToLowerInvariant();
            return p.EndsWith(".fbx") || p.EndsWith(".glb") || p.EndsWith(".gltf") || p.EndsWith(".obj") || p.EndsWith(".prefab");
        }
    }
}
