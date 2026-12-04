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
        public static readonly Color Water = new(0.48f, 0.90f, 0.84f, 1f);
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
            var shader = Shader.Find("Neuralis/WaterLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader);
            m.SetColor("_BaseColor", Water);
            m.color = Water;
            var nrm = MakeRippleNormal(128);
            m.SetTexture("_BumpMap", nrm);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 0.72f);
            m.SetFloat("_Smoothness", 0.96f);
            if (m.HasProperty("_Fresnel")) m.SetColor("_Fresnel", new Color(0.82f, 0.97f, 0.94f, 1f));
            if (m.HasProperty("_RipplePhase")) m.SetFloat("_RipplePhase", 2.35f);
            m.SetTextureScale("_BumpMap", new Vector2(2.8f, 2.8f));
            return m;
        }

        public static Material UnlitAccent(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }

        public static Material Emissive(Color color, float intensity = 4f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = color };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.35f);
            m.SetFloat("_Metallic", 0f);
            var hdr = color * intensity;
            hdr.a = 1f;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", hdr);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        static Texture2D MakeRippleNormal(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = x / (float)size;
                    var v = y / (float)size;
                    var hL = Mathf.PerlinNoise(u * 7.2f - 0.02f, v * 7.2f);
                    var hR = Mathf.PerlinNoise(u * 7.2f + 0.02f, v * 7.2f);
                    var hD = Mathf.PerlinNoise(u * 7.2f, v * 7.2f - 0.02f);
                    var hU = Mathf.PerlinNoise(u * 7.2f, v * 7.2f + 0.02f);
                    var n = new Vector3(hL - hR, 0.35f, hD - hU).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            tex.Apply(true, false);
            return tex;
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
                    var u = x / (float)size * 4.2f + Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.55f;
                    var v = y / (float)size * 4.2f + Mathf.PerlinNoise(x * 0.03f + 20f, y * 0.03f) * 0.55f;
                    var cell = VoronoiEdge(u, v);
                    var mortar = cell < 0.038f ? 1f : 0f;
                    var grain = Mathf.PerlinNoise(x * 0.07f, y * 0.07f);
                    height[x, y] = mortar > 0.5f ? 0.42f : 0.52f + grain * 0.05f;
                    var stone = 0.93f + grain * 0.02f;
                    var r = mortar > 0.5f ? 0.88f : stone;
                    var g = mortar > 0.5f ? 0.875f : stone - 0.004f;
                    var b = mortar > 0.5f ? 0.85f : stone - 0.016f;
                    albedo.SetPixel(x, y, new Color(r, g, b, 1f));
                    var occ = mortar > 0.5f ? 0.82f : 0.96f + grain * 0.03f;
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
            var m = Lit(new Color(0.96f, 0.95f, 0.92f, 1f), 0.06f);
            m.mainTexture = maps.albedo;
            m.SetTexture("_BaseMap", maps.albedo);
            m.SetTexture("_BumpMap", maps.normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 0.12f);
            m.SetTexture("_OcclusionMap", maps.ao);
            m.SetFloat("_OcclusionStrength", 0.16f);
            m.mainTextureScale = new Vector2(5.2f, 5.2f);
            m.SetTextureScale("_BaseMap", new Vector2(5.2f, 5.2f));
            m.SetTextureScale("_BumpMap", new Vector2(5.2f, 5.2f));
            m.SetTextureScale("_OcclusionMap", new Vector2(5.2f, 5.2f));
            return m;
        }

        static float VoronoiEdge(float u, float v)
        {
            var ix = Mathf.Floor(u);
            var iy = Mathf.Floor(v);
            var fx = u - ix;
            var fy = v - iy;
            var best = 8f;
            var second = 8f;
            for (var oy = -1; oy <= 1; oy++)
            {
                for (var ox = -1; ox <= 1; ox++)
                {
                    var jx = Hash2(ix + ox, iy + oy);
                    var jy = Hash2(ix + ox + 19.1f, iy + oy + 7.7f);
                    var dx = ox + jx - fx;
                    var dy = oy + jy - fy;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < best)
                    {
                        second = best;
                        best = d;
                    }
                    else if (d < second) second = d;
                }
            }
            return second - best;
        }

        static float Hash2(float x, float y)
        {
            var s = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return s - Mathf.Floor(s);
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
            DropCollider(go);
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
            DropCollider(go);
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
            DropCollider(go);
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
            DropCollider(go);
            return go;
        }

        public static void DropCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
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

        public static void NoShadow(GameObject go)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }
}
