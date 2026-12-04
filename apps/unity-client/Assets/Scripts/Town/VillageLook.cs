using System.Collections.Generic;
using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Saturated clean palette sampled from the stylized village reference.
    /// </summary>
    public static class VillageLook
    {
        public static readonly Color RoofCoral = Hex(0xDC7A90);
        public static readonly Color RoofTeal = Hex(0x4DB8A6);
        public static readonly Color RoofTerracotta = Hex(0xC85E52);
        public static readonly Color RoofSlate = Hex(0x4A6280);
        public static readonly Color WallTan = Hex(0xE2B488);
        public static readonly Color WallTanDeep = Hex(0xC48458);
        public static readonly Color WallSand = Hex(0xE8C496);
        public static readonly Color WallGray = Hex(0xC8C2BA);
        public static readonly Color WallStone = Hex(0xB89068);
        public static readonly Color TrimTeal = Hex(0x4A9A8C);
        public static readonly Color WindowFrame = Hex(0x6E7A88);
        public static readonly Color WindowGlass = Hex(0x7AA0B4);
        public static readonly Color WindowNight = Hex(0xF4B84A);
        public static readonly Color DoorWood = Hex(0x6B4A32);
        public static readonly Color Cream = Hex(0xC8C2B6);
        public static readonly Color CreamShadow = Hex(0xA8A398);
        public static readonly Color Fountain = Hex(0x9A968E);
        public static readonly Color Water = new(0.32f, 0.88f, 0.80f, 1f);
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

        public static Material Flat(Color color, float smoothness = 0.04f)
        {
            var m = Lit(color, smoothness, 0f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
            m.DisableKeyword("_SPECULARHIGHLIGHTS_ON");
            m.DisableKeyword("_ENVIRONMENTREFLECTIONS_ON");
            return m;
        }

        public static Material WaterMat()
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (unlit != null)
            {
                var u = new Material(unlit) { color = Water };
                if (u.HasProperty("_BaseColor")) u.SetColor("_BaseColor", Water);
                u.mainTexture = Texture2D.whiteTexture;
                if (u.HasProperty("_BaseMap")) u.SetTexture("_BaseMap", Texture2D.whiteTexture);
                return u;
            }
            var m = Lit(Water, 0.92f, 0.0f);
            m.SetColor("_BaseColor", Water);
            m.color = Water;
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Water * 0.35f);
            }
            return m;
        }

        public static Texture2D CreamCobble(int size = 128) => MakeCobbleMaps(size).albedo;

        public static (Texture2D albedo, Texture2D normal, Texture2D ao) MakeCobbleMaps(int size = 256)
        {
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var ao = new Texture2D(size, size, TextureFormat.RGBA32, true);
            albedo.wrapMode = normal.wrapMode = ao.wrapMode = TextureWrapMode.Repeat;
            albedo.filterMode = FilterMode.Bilinear;
            normal.filterMode = FilterMode.Bilinear;
            ao.filterMode = FilterMode.Bilinear;

            var height = new float[size, size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = x / (float)size * 8f;
                    var v = y / (float)size * 8f;
                    var cell = Mathf.Min(StoneEdge(u, v), StoneEdge(u + 0.12f, v + 0.07f));
                    var mortar = cell < 0.07f ? 1f : 0f;
                    var grain = Mathf.PerlinNoise(x * 0.11f, y * 0.11f);
                    height[x, y] = mortar > 0.5f ? 0.12f : 0.55f + grain * 0.18f;
                    var stone = 0.82f + grain * 0.04f;
                    var r = mortar > 0.5f ? 0.56f : stone - 0.01f;
                    var g = mortar > 0.5f ? 0.55f : stone - 0.015f;
                    var b = mortar > 0.5f ? 0.53f : stone - 0.04f;
                    albedo.SetPixel(x, y, new Color(r, g, b, 1f));
                    var occ = mortar > 0.5f ? 0.55f : 0.92f + grain * 0.05f;
                    ao.SetPixel(x, y, new Color(occ, occ, occ, 1f));
                }
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var xl = height[(x + size - 1) % size, y];
                    var xr = height[(x + 1) % size, y];
                    var yd = height[x, (y + size - 1) % size];
                    var yu = height[x, (y + 1) % size];
                    var n = new Vector3(xl - xr, 1.6f, yd - yu).normalized;
                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            albedo.Apply(true, false);
            normal.Apply(true, false);
            ao.Apply(true, false);
            return (albedo, normal, ao);
        }

        public static Material CobbleMat()
        {
            var maps = MakeCobbleMaps(256);
            var m = Lit(new Color(0.86f, 0.85f, 0.82f, 1f), 0.06f);
            m.mainTexture = maps.albedo;
            m.SetTexture("_BaseMap", maps.albedo);
            m.SetTexture("_BumpMap", maps.normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 0.85f);
            m.SetTexture("_OcclusionMap", maps.ao);
            m.SetFloat("_OcclusionStrength", 0.75f);
            m.mainTextureScale = new Vector2(10f, 10f);
            m.SetTextureScale("_BaseMap", new Vector2(10f, 10f));
            m.SetTextureScale("_BumpMap", new Vector2(10f, 10f));
            m.SetTextureScale("_OcclusionMap", new Vector2(10f, 10f));
            return m;
        }

        static float StoneEdge(float u, float v)
        {
            var ix = Mathf.Floor(u);
            var iy = Mathf.Floor(v);
            var fx = u - ix;
            var fy = v - iy;
            var jx = (Mathf.Sin(ix * 12.9898f + iy * 4.141f) * 43758.54f);
            jx = jx - Mathf.Floor(jx);
            var jy = (Mathf.Sin(iy * 78.233f + ix * 2.17f) * 23421.63f);
            jy = jy - Mathf.Floor(jy);
            var cx = 0.5f + (jx - 0.5f) * 0.28f;
            var cy = 0.5f + (jy - 0.5f) * 0.28f;
            return Mathf.Max(Mathf.Abs(fx - cx), Mathf.Abs(fy - cy));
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

        /// <summary>Smooth round-arch plaster gateway: two piers + a true semicircle opening.</summary>
        public static Mesh ArchWall(float width, float height, float depth, float holeW, float holeH)
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            var hw = width * 0.5f;
            var hd = depth * 0.5f;
            var r = holeW * 0.5f;
            var spring = Mathf.Max(0.35f, holeH - r);
            const int segs = 20;

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }

            Vector3 Arch(float t, float rad, float z)
            {
                var ang = Mathf.PI * t;
                return new Vector3(Mathf.Cos(ang) * rad, spring + Mathf.Sin(ang) * rad, z);
            }

            foreach (var z in new[] { hd, -hd })
            {
                var flip = z > 0f;
                void F(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    if (flip) Quad(a, b, c, d);
                    else Quad(d, c, b, a);
                }
                F(new Vector3(-hw, 0f, z), new Vector3(-r, 0f, z), new Vector3(-r, height, z), new Vector3(-hw, height, z));
                F(new Vector3(r, 0f, z), new Vector3(hw, 0f, z), new Vector3(hw, height, z), new Vector3(r, height, z));
                for (var i = 0; i < segs; i++)
                {
                    var t0 = i / (float)segs;
                    var t1 = (i + 1) / (float)segs;
                    var a0 = Arch(t0, r, z);
                    var a1 = Arch(t1, r, z);
                    F(a0, a1, new Vector3(a1.x, height, z), new Vector3(a0.x, height, z));
                }
            }

            // Thickness: left/right outer, inner arch soffit, inner pier faces.
            Quad(new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), new Vector3(-hw, height, hd), new Vector3(-hw, height, -hd));
            Quad(new Vector3(hw, 0f, hd), new Vector3(hw, 0f, -hd), new Vector3(hw, height, -hd), new Vector3(hw, height, hd));
            Quad(new Vector3(-hw, height, hd), new Vector3(hw, height, hd), new Vector3(hw, height, -hd), new Vector3(-hw, height, -hd));
            Quad(new Vector3(-r, 0f, hd), new Vector3(-r, 0f, -hd), new Vector3(-r, spring, -hd), new Vector3(-r, spring, hd));
            Quad(new Vector3(r, 0f, -hd), new Vector3(r, 0f, hd), new Vector3(r, spring, hd), new Vector3(r, spring, -hd));
            for (var i = 0; i < segs; i++)
            {
                var t0 = i / (float)segs;
                var t1 = (i + 1) / (float)segs;
                var f0 = Arch(t0, r, hd);
                var f1 = Arch(t1, r, hd);
                var b0 = Arch(t0, r, -hd);
                var b1 = Arch(t1, r, -hd);
                Quad(f0, b0, b1, f1);
            }

            var mesh = new Mesh { name = "ArchWall" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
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
