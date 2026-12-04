using System.Collections.Generic;
using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Saturated clean palette sampled from the stylized village reference.
    /// </summary>
    public static class VillageLook
    {
        public static readonly Color RoofCoral = Hex(0xE98A9C);
        public static readonly Color RoofTeal = Hex(0x5EC8B4);
        public static readonly Color RoofTerracotta = Hex(0xD56B5C);
        public static readonly Color RoofSlate = Hex(0x4A6280);
        public static readonly Color WallTan = Hex(0xE09A62);
        public static readonly Color WallTanDeep = Hex(0xC47A4A);
        public static readonly Color WallSand = Hex(0xE8B070);
        public static readonly Color WallGray = Hex(0xC5C0B8);
        public static readonly Color WallStone = Hex(0xC4A074);
        public static readonly Color TrimTeal = Hex(0x5AAA9C);
        public static readonly Color WindowFrame = Hex(0x8A96A4);
        public static readonly Color WindowGlass = Hex(0xA8C4D2);
        public static readonly Color WindowNight = Hex(0xF0C14A);
        public static readonly Color DoorWood = Hex(0x6B4A32);
        public static readonly Color Cream = Hex(0xF3F0E8);
        public static readonly Color CreamShadow = Hex(0xE4DFD4);
        public static readonly Color Fountain = Hex(0xF4F2EE);
        public static readonly Color Water = new(0.62f, 0.88f, 0.84f, 0.92f);
        public static readonly Color GrassA = Hex(0x4A7A38);
        public static readonly Color GrassB = Hex(0x3E6A32);
        public static readonly Color LeafA = Hex(0x2E8C52);
        public static readonly Color LeafB = Hex(0x3EAD5C);
        public static readonly Color LeafC = Hex(0x247A48);
        public static readonly Color Banner = Hex(0xC4456A);
        public static readonly Color LampTeal = Hex(0x2EBFB0);
        public static readonly Color Wood = Hex(0x8B5A32);
        public static readonly Color Cloud = Hex(0xF7FBFF);

        static readonly Dictionary<int, Material> LitCache = new();

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static Material Lit(Color color, float smoothness = 0.18f, float metallic = 0f)
        {
            var key = color.GetHashCode() * 397 ^ smoothness.GetHashCode() ^ (metallic.GetHashCode() * 17);
            if (LitCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = color };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            LitCache[key] = m;
            return m;
        }

        public static Material WaterMat()
        {
            var m = Lit(Water, 0.94f, 0.02f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            var c = Water;
            m.SetColor("_BaseColor", c);
            m.color = c;
            return m;
        }

        public static Texture2D CreamCobble(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var n = Mathf.PerlinNoise(x * 0.055f, y * 0.055f);
                    var mortar = Mathf.PerlinNoise(x * 0.28f + 8f, y * 0.28f + 3f);
                    var g = 0.94f + n * 0.02f - mortar * 0.012f;
                    var r = 0.955f + n * 0.016f - mortar * 0.01f;
                    var b = 0.91f + n * 0.016f - mortar * 0.01f;
                    tex.SetPixel(x, y, new Color(r, g, b, 1f));
                }
            }
            tex.Apply(true, false);
            return tex;
        }

        public static Mesh GablePrism(float width, float depth, float height)
        {
            var w = width * 0.5f;
            var d = depth * 0.5f;
            var h = height;
            var v = new Vector3[]
            {
                new(-w, 0f, -d), new(w, 0f, -d), new(0f, h, -d),
                new(-w, 0f, d), new(w, 0f, d), new(0f, h, d),
            };
            // Clockwise from outside so gable faces are not inverted.
            var tris = new[]
            {
                0, 2, 1,
                3, 4, 5,
                0, 3, 5, 0, 5, 2,
                1, 2, 5, 1, 5, 4,
                0, 1, 4, 0, 4, 3,
            };
            var mesh = new Mesh { name = "GableRoof" };
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        public static GameObject Box(string name, Vector3 size, Material mat, Transform parent, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Cylinder(string name, float radius, float height, Material mat, Transform parent, Vector3 pos, int extra = 0)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Sphere(string name, float diameter, Material mat, Transform parent, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject QuadGround(string name, float w, float d, Material mat, Transform parent, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(w, d, 1f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static void Recolor(GameObject root, Color tint, float mix = 0.55f)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    var mixed = Color.Lerp(c, tint, mix);
                    mixed.a = c.a;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", mixed);
                    m.color = mixed;
                    mats[i] = m;
                }
                r.materials = mats;
            }
        }

        public static void EnableShadows(GameObject root)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }
    }
}
