using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Procedural low-poly buildings matching the coral/teal village reference.
    /// Vendor meshes (KayKit / Kenney / Quaternius) dress trees, props, and residents.
    /// </summary>
    public static class StylizedKit
    {
        public static GameObject House(Transform parent, Vector3 pos, Quaternion rot, Color wall, Color roof, string name, bool awning = false, bool streetFront = false)
        {
            if (!streetFront)
            {
                var packed = PackKit.House(parent, pos, rot, wall, roof, name, awning);
                if (packed != null)
                {
                    AttachWindowPanes(packed.transform);
                    return packed;
                }
            }

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            var style = Hash(name.Length * 11.3f + pos.x * 0.17f);
            var gableToStreet = streetFront || style > 0.28f;
            var tall = streetFront ? style > 0.38f : style > 0.62f;
            var tealBelt = style < 0.22f;
            var bodyH = tall ? 3.42f : 2.32f;
            var bodyW = streetFront
                ? 3.95f + style * 0.18f
                : gableToStreet ? 2.95f + style * 0.35f : 3.75f + style * 0.3f;
            var bodyD = streetFront
                ? 3.15f + (1f - style) * 0.2f
                : gableToStreet ? 3.85f + (1f - style) * 0.3f : 2.85f + style * 0.25f;

            var wallMat = VillageLook.Flat(wall);
            var roofMat = VillageLook.Flat(roof);
            var trim = VillageLook.Flat(VillageLook.WindowFrame);
            var door = VillageLook.Flat(VillageLook.DoorWood, 0.12f);
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.35f);
            var plinth = VillageLook.Flat(VillageLook.CreamShadow);
            var beltCol = tealBelt ? VillageLook.TrimTeal : Color.Lerp(wall, VillageLook.WallTanDeep, 0.62f);
            var belt = VillageLook.Lit(beltCol, 0.12f);
            var quoin = VillageLook.Lit(Color.Lerp(wall, VillageLook.WallTanDeep, 0.4f), 0.12f);

            VillageLook.Box("Body", new Vector3(bodyW, bodyH, bodyD), wallMat, root.transform, new Vector3(0f, bodyH * 0.5f, 0f));
            VillageLook.Box("Plinth", new Vector3(bodyW + 0.22f, 0.18f, bodyD + 0.22f), plinth, root.transform, new Vector3(0f, 0.09f, 0f));
            VillageLook.Box("Belt", new Vector3(bodyW + 0.1f, 0.22f, bodyD + 0.1f), belt, root.transform, new Vector3(0f, 0.95f, 0f));
            VillageLook.Box("QuoinL", new Vector3(0.16f, bodyH * 0.92f, 0.16f), quoin, root.transform, new Vector3(-bodyW * 0.5f, bodyH * 0.5f, bodyD * 0.5f));
            VillageLook.Box("QuoinR", new Vector3(0.16f, bodyH * 0.92f, 0.16f), quoin, root.transform, new Vector3(bodyW * 0.5f, bodyH * 0.5f, bodyD * 0.5f));

            var roofYaw = gableToStreet ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            var roofW = gableToStreet ? bodyW + 0.55f : bodyD + 0.55f;
            var roofD = gableToStreet ? bodyD + 0.45f : bodyW + 0.45f;
            var roofH = tall ? 1.72f : 1.48f;
            VillageLook.MeshObject("Roof", VillageLook.GablePrism(roofW, roofD, roofH), roofMat, root.transform,
                new Vector3(0f, bodyH - 0.04f, 0f), roofYaw);
            var eave = VillageLook.Flat(Color.Lerp(roof, Color.black, 0.28f));
            VillageLook.Box("Eave", new Vector3(gableToStreet ? bodyW + 0.5f : bodyD + 0.5f, 0.08f, gableToStreet ? bodyD + 0.4f : bodyW + 0.4f),
                eave, root.transform, new Vector3(0f, bodyH - 0.02f, 0f));
            VillageLook.Box("Ridge", new Vector3(gableToStreet ? 0.1f : roofW, 0.08f, gableToStreet ? roofD : 0.1f),
                eave, root.transform, new Vector3(0f, bodyH + roofH, 0f));

            VillageLook.Box("Chimney", new Vector3(0.38f, 1.05f, 0.38f), VillageLook.Lit(VillageLook.WallTanDeep, 0.16f),
                root.transform, new Vector3(bodyW * 0.28f, bodyH + roofH * 0.45f, -bodyD * 0.22f));
            VillageLook.Box("ChimneyCap", new Vector3(0.46f, 0.08f, 0.46f), VillageLook.Lit(VillageLook.CreamShadow, 0.14f),
                root.transform, new Vector3(bodyW * 0.28f, bodyH + roofH * 0.45f + 0.56f, -bodyD * 0.22f));

            var zFront = bodyD * 0.5f + 0.03f;
            VillageLook.Box("Door", new Vector3(0.62f, 1.22f, 0.1f), door, root.transform, new Vector3(0f, 0.7f, zFront));
            VillageLook.Box("DoorStep", new Vector3(0.85f, 0.12f, 0.42f), plinth, root.transform, new Vector3(0f, 0.06f, zFront + 0.18f));
            Window(root.transform, new Vector3(-bodyW * 0.3f, 1.38f, zFront), glass, trim, 0.48f, 0.62f, flower: true);
            Window(root.transform, new Vector3(bodyW * 0.3f, 1.38f, zFront), glass, trim, 0.48f, 0.62f, flower: style > 0.3f);
            if (tall)
            {
                Window(root.transform, new Vector3(-bodyW * 0.28f, 2.55f, zFront), glass, trim, 0.42f, 0.5f);
                Window(root.transform, new Vector3(bodyW * 0.28f, 2.55f, zFront), glass, trim, 0.42f, 0.5f);
            }
            Window(root.transform, new Vector3(bodyW * 0.5f + 0.03f, 1.38f, -0.45f), glass, trim, 0.44f, 0.58f, 90f);
            Window(root.transform, new Vector3(bodyW * 0.5f + 0.03f, 1.38f, 0.45f), glass, trim, 0.44f, 0.58f, 90f);
            if (tall)
                Window(root.transform, new Vector3(bodyW * 0.5f + 0.03f, 2.52f, 0f), glass, trim, 0.4f, 0.48f, 90f);

            var shutter = VillageLook.Lit(Color.Lerp(roof, VillageLook.TrimTeal, 0.25f), 0.16f);
            VillageLook.Box("ShutL", new Vector3(0.12f, 0.62f, 0.05f), shutter, root.transform, new Vector3(-bodyW * 0.3f - 0.32f, 1.38f, zFront));
            VillageLook.Box("ShutR", new Vector3(0.12f, 0.62f, 0.05f), shutter, root.transform, new Vector3(-bodyW * 0.3f + 0.32f, 1.38f, zFront));

            if (streetFront || style > 0.32f)
            {
                VillageLook.MeshObject("DormerRoof", VillageLook.GablePrism(1.05f, 0.9f, 0.58f), roofMat, root.transform,
                    new Vector3(-0.55f, bodyH + 0.08f, zFront - 0.55f), Quaternion.identity);
                Window(root.transform, new Vector3(-0.55f, bodyH - 0.02f, zFront - 0.12f), glass, trim, 0.32f, 0.34f);
            }

            if (awning || (streetFront && style > 0.4f))
            {
                var awnCol = style > 0.55f ? VillageLook.RoofTeal : VillageLook.RoofCoral;
                var awn = VillageLook.Box("Awning", new Vector3(bodyW * 0.78f, 0.08f, 1.05f), VillageLook.Lit(awnCol, 0.26f),
                    root.transform, new Vector3(0f, 1.72f, zFront + 0.38f));
                awn.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            }

            if (streetFront && style > 0.5f)
            {
                VillageLook.Box("BannerCloth", new Vector3(0.42f, 0.95f, 0.05f), VillageLook.Lit(VillageLook.Banner, 0.3f),
                    root.transform, new Vector3(bodyW * 0.42f, 2.05f, zFront + 0.06f));
            }

            return root;
        }

        public static void AttachWindowPanes(Transform root)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name == "WindowPane") return;
            }
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            var plaza = new Vector3(38f, 0f, 38f);
            var dir = plaza - root.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.4f);
            var right = Vector3.Cross(Vector3.up, dir);
            var y0 = b.min.y + Mathf.Clamp(b.size.y * 0.38f, 1.15f, 1.55f);
            var y1 = b.min.y + Mathf.Clamp(b.size.y * 0.62f, 1.85f, 2.35f);
            var depth = Mathf.Min(b.extents.x, b.extents.z);
            var front = b.center + dir * (depth + 0.04f);
            var town = root.parent != null ? root.parent : root;
            void Pane(Vector3 world, Vector3 size)
            {
                var holder = new GameObject("WindowPane").transform;
                holder.SetParent(town, true);
                holder.position = world;
                holder.rotation = Quaternion.LookRotation(dir, Vector3.up);
                holder.localScale = Vector3.one;
                VillageLook.Box("WindowPane", size, glass, holder, Vector3.zero);
            }
            Pane(new Vector3(front.x, y0, front.z) + right * -0.48f, new Vector3(0.42f, 0.56f, 0.04f));
            Pane(new Vector3(front.x, y0, front.z) + right * 0.48f, new Vector3(0.42f, 0.56f, 0.04f));
            if (b.size.y > 3.4f)
                Pane(new Vector3(front.x, y1, front.z), new Vector3(0.36f, 0.44f, 0.04f));
        }

        public static GameObject TownHall(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("TownHall");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wall = VillageLook.Lit(VillageLook.WallSand, 0.14f);
            var wallDeep = VillageLook.Lit(VillageLook.WallTanDeep, 0.14f);
            var roof = VillageLook.Lit(VillageLook.RoofCoral, 0.2f);
            var cream = VillageLook.Lit(VillageLook.Fountain, 0.12f);
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.62f);
            var trim = VillageLook.Lit(VillageLook.WindowFrame, 0.18f);

            VillageLook.Box("Base", new Vector3(4.6f, 2.85f, 3.9f), wall, root.transform, new Vector3(0f, 1.42f, 0f));
            VillageLook.Box("Belt", new Vector3(4.78f, 0.26f, 4.08f), wallDeep, root.transform, new Vector3(0f, 1.85f, 0f));
            VillageLook.MeshObject("Roof", VillageLook.GablePrism(5.15f, 4.35f, 1.45f), roof, root.transform,
                new Vector3(0f, 2.82f, 0f), Quaternion.identity);

            Tower(root.transform, new Vector3(-2.05f, 0f, -1.15f), 1.45f, 4.55f, wall, roof);
            Tower(root.transform, new Vector3(2.05f, 0f, -1.15f), 1.45f, 4.05f, wall, VillageLook.Lit(VillageLook.RoofTeal, 0.2f));

            VillageLook.Box("Steps", new Vector3(2.55f, 0.22f, 0.85f), cream, root.transform, new Vector3(0f, 0.11f, 2.28f));
            Window(root.transform, new Vector3(-1.05f, 1.55f, 1.98f), glass, trim, 0.5f, 0.82f);
            Window(root.transform, new Vector3(1.05f, 1.55f, 1.98f), glass, trim, 0.5f, 0.82f);
            VillageLook.Box("Door", new Vector3(0.82f, 1.42f, 0.12f), VillageLook.Lit(VillageLook.DoorWood, 0.28f),
                root.transform, new Vector3(0f, 0.82f, 1.98f));
            return root;
        }

        public static GameObject Library(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = House(parent, pos, rot, VillageLook.WallTan, VillageLook.RoofTeal, "Library");
            VillageLook.Box("Stack", new Vector3(1.4f, 0.32f, 0.32f), VillageLook.Lit(VillageLook.Cream, 0.18f),
                root.transform, new Vector3(0f, 1.72f, 1.22f));
            return root;
        }

        public static GameObject Cafe(Transform parent, Vector3 pos, Quaternion rot)
        {
            return House(parent, pos, rot, VillageLook.WallGray, VillageLook.RoofCoral, "Cafe", awning: true);
        }

        public static GameObject Workshop(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = House(parent, pos, rot, VillageLook.WallTan, VillageLook.RoofTerracotta, "Workshop");
            VillageLook.Box("Crate", new Vector3(0.7f, 0.55f, 0.7f), VillageLook.Lit(VillageLook.Wood, 0.32f),
                root.transform, new Vector3(1.7f, 0.28f, 1.1f));
            VillageLook.Cylinder("Stack", 0.16f, 1.3f, VillageLook.Lit(HexColor(0x3F3F46), 0.28f),
                root.transform, new Vector3(1.15f, 2.55f, -0.4f));
            return root;
        }

        public static GameObject Fountain(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Fountain");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var stone = VillageLook.Flat(VillageLook.Fountain, 0.16f);
            var water = VillageLook.WaterMat();

            VillageLook.Cylinder("Plinth", 3.15f, 0.18f, stone, root.transform, new Vector3(0f, 0.09f, 0f));
            VillageLook.Cylinder("Basin", 2.65f, 0.48f, stone, root.transform, new Vector3(0f, 0.33f, 0f));
            VillageLook.NoShadow(VillageLook.Cylinder("WaterOuter", 2.48f, 0.07f, water, root.transform, new Vector3(0f, 0.61f, 0f)));
            LipRing(root.transform, 2.58f, 0.16f, 0.1f, 0.62f, VillageLook.Flat(VillageLook.CreamShadow, 0.12f), "Rim");
            VillageLook.NoShadow(VillageLook.Cylinder("Inner", 0.95f, 0.72f, stone, root.transform, new Vector3(0f, 0.7f, 0f)));
            VillageLook.NoShadow(VillageLook.Cylinder("Bowl", 1.28f, 0.16f, stone, root.transform, new Vector3(0f, 1.10f, 0f)));
            VillageLook.NoShadow(VillageLook.Cylinder("WaterInner", 1.16f, 0.06f, water, root.transform, new Vector3(0f, 1.22f, 0f)));
            LipRing(root.transform, 1.24f, 0.14f, 0.08f, 1.22f, VillageLook.Flat(VillageLook.CreamShadow, 0.12f), "BowlRim");

            var spec = VillageLook.Lit(new Color(0.78f, 0.96f, 0.92f), 0.98f);
            VillageLook.NoShadow(VillageLook.Sphere("Spec", 0.7f, spec, root.transform, new Vector3(0.62f, 0.66f, 0.18f)));
            VillageLook.NoShadow(VillageLook.Cylinder("Spout", 0.08f, 0.42f, water, root.transform, new Vector3(0.12f, 1.48f, 0.1f)));
            VillageLook.NoShadow(VillageLook.Sphere("Splash", 0.28f, water, root.transform, new Vector3(0.12f, 1.72f, 0.1f)));
            for (var i = 0; i < 12; i++)
            {
                var a = i / 12f * Mathf.PI * 2f;
                var drop = VillageLook.Sphere($"Drop_{i}", 0.09f + Hash(i * 4.2f) * 0.06f, water, root.transform,
                    new Vector3(Mathf.Cos(a) * 0.55f, 1.38f + Hash(i * 9.1f) * 0.28f, Mathf.Sin(a) * 0.55f));
                VillageLook.NoShadow(drop);
            }

            VillageLook.NoShadow(CubeTree(root.transform, new Vector3(0f, 1.18f, 0f), 0.58f));
            return root;
        }

        public static GameObject CubeTree(Transform parent, Vector3 localPos, float scale)
        {
            var root = new GameObject("CubeTree");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localScale = Vector3.one * scale;
            var trunk = VillageLook.Lit(VillageLook.Wood, 0.18f);
            var leafA = VillageLook.Lit(VillageLook.LeafA, 0.1f);
            var leafB = VillageLook.Lit(VillageLook.LeafB, 0.1f);
            var leafC = VillageLook.Lit(VillageLook.LeafC, 0.1f);
            VillageLook.Box("Trunk", new Vector3(0.22f, 0.48f, 0.22f), trunk, root.transform, new Vector3(0f, 0.1f, 0f));

            var n = 72;
            for (var i = 0; i < n; i++)
            {
                var h = Hash(i * 19.17f + 3.1f);
                var h2 = Hash(i * 7.7f + 11.3f);
                var h3 = Hash(i * 13.9f + 0.7f);
                var yaw = h * Mathf.PI * 2f;
                var pitch = (h2 - 0.42f) * 1.15f;
                var r = 0.05f + h3 * 0.78f;
                var y = 0.18f + Mathf.Abs(Mathf.Sin(h2 * 6.2f)) * 1.45f + h * 0.32f;
                var mat = h2 < 0.33f ? leafA : h2 < 0.66f ? leafB : leafC;
                var size = 0.07f + h3 * 0.09f;
                var cube = VillageLook.Box($"Leaf_{i}", Vector3.one * size, mat,
                    root.transform, new Vector3(Mathf.Cos(yaw) * r * Mathf.Cos(pitch), y, Mathf.Sin(yaw) * r * Mathf.Cos(pitch)));
                cube.transform.localRotation = Quaternion.Euler(h * 50f, h2 * 80f, h3 * 40f);
            }
            return root;
        }

        public static GameObject RoundedTree(Transform parent, Vector3 pos, float scale)
        {
            var root = new GameObject("RoundedTree");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * scale;
            var trunk = VillageLook.Lit(VillageLook.Wood, 0.18f);
            var leaf = VillageLook.Lit(Color.Lerp(VillageLook.LeafA, VillageLook.LeafB, Hash(pos.x + pos.z)), 0.1f);
            VillageLook.Cylinder("Trunk", 0.16f, 1.15f, trunk, root.transform, new Vector3(0f, 0.55f, 0f));
            VillageLook.Sphere("Canopy", 1.55f, leaf, root.transform, new Vector3(0f, 1.55f, 0f));
            VillageLook.Sphere("CanopyR", 1.05f, VillageLook.Lit(VillageLook.LeafC, 0.1f), root.transform, new Vector3(0.45f, 1.45f, 0.2f));
            VillageLook.Sphere("CanopyL", 0.95f, VillageLook.Lit(VillageLook.LeafB, 0.1f), root.transform, new Vector3(-0.4f, 1.7f, -0.15f));
            VillageLook.Sphere("CanopyT", 0.72f, leaf, root.transform, new Vector3(0.05f, 2.15f, 0.05f));
            return root;
        }

        public static GameObject Cloud(Transform parent, Vector3 pos, float scale)
        {
            var root = new GameObject("Cloud");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var mat = VillageLook.Lit(new Color(0.95f, 0.97f, 1f), 0.04f);
            var n = 11;
            for (var i = 0; i < n; i++)
            {
                var h = Hash(i * 17.3f + pos.x);
                var h2 = Hash(i * 9.1f + pos.z);
                var h3 = Hash(i * 5.7f + scale);
                var layer = i < 7 ? 0f : 0.4f;
                var local = new Vector3((h - 0.5f) * 2.2f, 0.2f + layer + h2 * 0.38f, (h3 - 0.5f) * 1.15f);
                var d = 0.9f + h * 0.55f;
                VillageLook.Sphere($"Puff_{i}", d, mat, root.transform, local);
            }
            root.transform.localScale = new Vector3(scale, scale * 0.78f, scale);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return root;
        }

        public static GameObject Lamp(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Lamp");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var teal = VillageLook.Lit(VillageLook.LampTeal, 0.32f);
            VillageLook.Cylinder("Pole", 0.07f, 2.15f, teal, root.transform, new Vector3(0f, 1.08f, 0f));
            VillageLook.Box("Arm", new Vector3(0.08f, 0.08f, 0.28f), teal, root.transform, new Vector3(0f, 2.18f, 0f));
            var head = VillageLook.Box("LampHead", new Vector3(0.32f, 0.38f, 0.32f), VillageLook.Lit(new Color(1f, 0.92f, 0.7f), 0.55f),
                root.transform, new Vector3(0f, 2.22f, 0f));
            var pool = VillageLook.Cylinder("LampPool", 1.45f, 0.03f,
                VillageLook.Emissive(new Color(1f, 0.86f, 0.58f), 1.15f),
                root.transform, new Vector3(0f, 0.03f, 0f));
            VillageLook.NoShadow(pool);
            pool.SetActive(false);
            var light = head.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.38f);
            light.range = 16f;
            light.intensity = 0f;
            light.enabled = false;
            return root;
        }

        public static GameObject Bench(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Bench");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var mat = VillageLook.Lit(VillageLook.RoofTeal, 0.2f);
            VillageLook.Box("Seat", new Vector3(1.4f, 0.14f, 0.44f), mat, root.transform, new Vector3(0f, 0.38f, 0f));
            VillageLook.Box("LegL", new Vector3(0.12f, 0.36f, 0.44f), mat, root.transform, new Vector3(-0.54f, 0.18f, 0f));
            VillageLook.Box("LegR", new Vector3(0.12f, 0.36f, 0.44f), mat, root.transform, new Vector3(0.54f, 0.18f, 0f));
            return root;
        }

        public static GameObject BannerPole(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Banner");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            VillageLook.Cylinder("Pole", 0.05f, 2.45f, VillageLook.Lit(VillageLook.Wood, 0.22f), root.transform, new Vector3(0f, 1.22f, 0f));
            VillageLook.Box("Cloth", new Vector3(0.55f, 1.15f, 0.06f), VillageLook.Lit(VillageLook.Banner, 0.32f),
                root.transform, new Vector3(0.32f, 1.58f, 0f));
            VillageLook.Box("ClothB", new Vector3(0.5f, 0.85f, 0.05f), VillageLook.Lit(VillageLook.RoofCoral, 0.32f),
                root.transform, new Vector3(0.3f, 1.35f, -0.04f));
            return root;
        }

        public static GameObject Cart(Transform parent, Vector3 pos, Quaternion rot)
        {
            var packed = PackKit.Wagon(parent, pos, rot);
            if (packed != null) return packed;
            var root = new GameObject("Cart");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wood = VillageLook.Lit(VillageLook.Wood, 0.28f);
            VillageLook.Box("Bed", new Vector3(1.65f, 0.16f, 1.08f), wood, root.transform, new Vector3(0f, 0.55f, 0f));
            VillageLook.Box("RailL", new Vector3(1.65f, 0.48f, 0.08f), wood, root.transform, new Vector3(0f, 0.8f, -0.52f));
            VillageLook.Box("RailR", new Vector3(1.65f, 0.48f, 0.08f), wood, root.transform, new Vector3(0f, 0.8f, 0.52f));
            Wheel(root.transform, new Vector3(-0.55f, 0.38f, 0.6f));
            Wheel(root.transform, new Vector3(-0.55f, 0.38f, -0.6f));
            Wheel(root.transform, new Vector3(0.55f, 0.38f, 0.6f));
            Wheel(root.transform, new Vector3(0.55f, 0.38f, -0.6f));
            VillageLook.Cylinder("BarrelA", 0.34f, 0.72f, VillageLook.Lit(HexColor(0x8B5A2B), 0.32f),
                root.transform, new Vector3(0.18f, 0.98f, 0.12f));
            VillageLook.Cylinder("BarrelB", 0.3f, 0.62f, VillageLook.Lit(HexColor(0x7A4A22), 0.32f),
                root.transform, new Vector3(-0.38f, 0.92f, -0.12f));
            return root;
        }

        public static GameObject GateArch(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Gate");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wall = VillageLook.Flat(VillageLook.WallTan);
            var deep = VillageLook.Flat(VillageLook.WallTanDeep);
            var plaster = VillageLook.Flat(VillageLook.WallTan);
            var stone = VillageLook.Flat(VillageLook.WallStone, 0.12f);
            var cream = VillageLook.Flat(VillageLook.Cream);

            VillageLook.MeshObject("Gatehouse", VillageLook.ArchWall(6.15f, 3.42f, 2.55f, 3.28f, 2.88f), plaster,
                root.transform, Vector3.zero, Quaternion.identity);
            VillageLook.MeshObject("ArchTrim", VillageLook.ArchWall(6.22f, 3.48f, 0.28f, 2.98f, 2.68f), stone,
                root.transform, new Vector3(0f, 0f, 1.38f), Quaternion.identity);
            VillageLook.MeshObject("ArchTrimB", VillageLook.ArchWall(6.22f, 3.48f, 0.28f, 2.98f, 2.68f), stone,
                root.transform, new Vector3(0f, 0f, -1.38f), Quaternion.identity);

            VillageLook.Box("BeltL", new Vector3(1.45f, 0.4f, 2.62f), stone, root.transform, new Vector3(-2.32f, 1.12f, 0f));
            VillageLook.Box("BeltR", new Vector3(1.45f, 0.4f, 2.62f), stone, root.transform, new Vector3(2.32f, 1.12f, 0f));
            VillageLook.Box("PlinthL", new Vector3(1.55f, 0.22f, 2.7f), cream, root.transform, new Vector3(-2.32f, 0.11f, 0f));
            VillageLook.Box("PlinthR", new Vector3(1.55f, 0.22f, 2.7f), cream, root.transform, new Vector3(2.32f, 0.11f, 0f));

            VillageLook.Box("Walkway", new Vector3(6.1f, 0.16f, 2.62f), plaster, root.transform, new Vector3(0f, 3.5f, 0f));
            VillageLook.Box("ParapetF", new Vector3(6.1f, 0.42f, 0.18f), plaster, root.transform, new Vector3(0f, 3.78f, 1.24f));
            VillageLook.Box("ParapetB", new Vector3(6.1f, 0.42f, 0.18f), plaster, root.transform, new Vector3(0f, 3.78f, -1.24f));
            for (var i = -2; i <= 2; i++)
            {
                VillageLook.Box($"CrenF_{i}", new Vector3(0.34f, 0.38f, 0.28f), plaster, root.transform,
                    new Vector3(i * 1.18f, 4.08f, 1.28f));
                VillageLook.Box($"CrenB_{i}", new Vector3(0.34f, 0.38f, 0.28f), plaster, root.transform,
                    new Vector3(i * 1.18f, 4.08f, -1.28f));
            }

            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.35f);
            var trim = VillageLook.Flat(VillageLook.WindowFrame);
            Window(root.transform, new Vector3(-2.35f, 2.35f, 1.3f), glass, trim, 0.38f, 0.48f);
            Window(root.transform, new Vector3(2.35f, 2.35f, 1.3f), glass, trim, 0.38f, 0.48f);

            PackKit.GateTowers(root.transform);
            if (root.transform.Find("PackTowerL") == null && root.transform.Find("BaseL") == null)
            {
                CrenellatedTower(root.transform, new Vector3(-3.35f, 0f, 0f), 1.7f, 5.35f, wall, deep);
                CrenellatedTower(root.transform, new Vector3(3.35f, 0f, 0f), 1.7f, 5.1f, wall, deep);
            }
            return root;
        }

        static void CrenellatedTower(Transform parent, Vector3 local, float size, float height, Material wall, Material deep)
        {
            VillageLook.Box("Tower", new Vector3(size, height, size), wall, parent, local + Vector3.up * (height * 0.5f));
            VillageLook.Box("Belt", new Vector3(size + 0.08f, 0.28f, size + 0.08f), deep, parent, local + Vector3.up * 1.35f);
            var top = height;
            VillageLook.Box("Cap", new Vector3(size + 0.12f, 0.16f, size + 0.12f), wall, parent, local + Vector3.up * top);
            VillageLook.Box("CrenFL", new Vector3(0.32f, 0.42f, 0.32f), wall, parent, local + new Vector3(-size * 0.38f, top + 0.28f, -size * 0.38f));
            VillageLook.Box("CrenFR", new Vector3(0.32f, 0.42f, 0.32f), wall, parent, local + new Vector3(size * 0.38f, top + 0.28f, -size * 0.38f));
            VillageLook.Box("CrenBL", new Vector3(0.32f, 0.42f, 0.32f), wall, parent, local + new Vector3(-size * 0.38f, top + 0.28f, size * 0.38f));
            VillageLook.Box("CrenBR", new Vector3(0.32f, 0.42f, 0.32f), wall, parent, local + new Vector3(size * 0.38f, top + 0.28f, size * 0.38f));
        }

        public static GameObject FlowerPatch(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Flowers");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var dirt = VillageLook.Flat(HexColor(0x4A7A38));
            VillageLook.Box("Bed", new Vector3(1.25f, 0.14f, 0.8f), dirt, root.transform, new Vector3(0f, 0.07f, 0f));
            for (var i = 0; i < 14; i++)
            {
                var h = Hash(i * 8.3f + pos.x);
                var col = Color.Lerp(VillageLook.RoofCoral, VillageLook.RoofTerracotta, h * 0.4f);
                VillageLook.Sphere($"Bloom_{i}", 0.16f + h * 0.06f, VillageLook.Flat(col),
                    root.transform, new Vector3((h - 0.5f) * 0.9f, 0.2f, (Hash(i * 3.7f) - 0.5f) * 0.5f));
            }
            return root;
        }

        public static GameObject Humanoid(Transform parent, Vector3 pos, Color tunic, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var skin = VillageLook.Lit(new Color(0.92f, 0.78f, 0.66f), 0.22f);
            var cloth = VillageLook.Lit(tunic, 0.2f);
            var dark = VillageLook.Lit(Color.Lerp(tunic, Color.black, 0.45f), 0.2f);
            VillageLook.Box("Pelvis", new Vector3(0.38f, 0.18f, 0.22f), cloth, root.transform, new Vector3(0f, 0.72f, 0f));
            VillageLook.Box("Torso", new Vector3(0.42f, 0.5f, 0.24f), cloth, root.transform, new Vector3(0f, 1.05f, 0f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            head.transform.localScale = Vector3.one * 0.32f;
            head.GetComponent<Renderer>().sharedMaterial = skin;
            VillageLook.DropCollider(head);
            VillageLook.Box("ArmL", new Vector3(0.12f, 0.48f, 0.12f), cloth, root.transform, new Vector3(-0.3f, 1.0f, 0f));
            VillageLook.Box("ArmR", new Vector3(0.12f, 0.48f, 0.12f), cloth, root.transform, new Vector3(0.3f, 1.0f, 0f));
            VillageLook.Box("LegL", new Vector3(0.14f, 0.62f, 0.14f), dark, root.transform, new Vector3(-0.12f, 0.32f, 0f));
            VillageLook.Box("LegR", new Vector3(0.14f, 0.62f, 0.14f), dark, root.transform, new Vector3(0.12f, 0.32f, 0f));
            var walk = root.AddComponent<WalkCycle>();
            walk.Bind(root.transform.Find("ArmL"), root.transform.Find("ArmR"), root.transform.Find("LegL"), root.transform.Find("LegR"));
            return root;
        }

        static void Tower(Transform parent, Vector3 local, float size, float height, Material wall, Material roof)
        {
            VillageLook.Box("Tower", new Vector3(size, height, size), wall, parent, local + Vector3.up * (height * 0.5f));
            VillageLook.Box("Cren", new Vector3(size + 0.08f, 0.22f, size + 0.08f), wall, parent, local + Vector3.up * height);
            VillageLook.MeshObject("TowerRoof", VillageLook.GablePrism(size + 0.22f, size + 0.22f, 0.55f), roof, parent,
                local + Vector3.up * (height + 0.22f), Quaternion.identity);
        }

        static void Window(Transform parent, Vector3 pos, Material glass, Material frame, float w = 0.38f, float h = 0.48f, float yaw = 0f, bool flower = false)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var frameGo = VillageLook.Box("Frame", new Vector3(w + 0.1f, h + 0.1f, 0.08f), frame, parent, pos);
            frameGo.transform.localRotation = rot;
            var glassGo = VillageLook.Box("Glass", new Vector3(w, h, 0.05f), glass, parent, pos + rot * Vector3.forward * 0.02f);
            glassGo.transform.localRotation = rot;
            var pane = VillageLook.Box("WindowPane", new Vector3(w * 0.92f, h * 0.92f, 0.03f), glass, parent,
                pos + rot * Vector3.forward * 0.01f);
            pane.transform.localRotation = rot;
            var mullion = VillageLook.Box("Mullion", new Vector3(0.04f, h, 0.06f), frame, parent, pos + rot * Vector3.forward * 0.03f);
            mullion.transform.localRotation = rot;
            if (!flower) return;
            var box = VillageLook.Box("FlowerBox", new Vector3(w + 0.12f, 0.12f, 0.22f), VillageLook.Lit(VillageLook.Wood, 0.2f),
                parent, pos + rot * new Vector3(0f, -h * 0.58f, 0.12f));
            box.transform.localRotation = rot;
            for (var i = 0; i < 4; i++)
            {
                var hx = (i - 1.5f) * 0.12f;
                var bloom = VillageLook.Sphere("Bloom", 0.1f, VillageLook.Flat(Color.Lerp(VillageLook.RoofCoral, VillageLook.RoofTerracotta, i * 0.2f)),
                    parent, pos + rot * new Vector3(hx, -h * 0.48f, 0.18f));
                bloom.transform.localScale = Vector3.one * (0.09f + i * 0.01f);
            }
        }

        public static GameObject Stall(Transform parent, Vector3 pos, Quaternion rot)
        {
            var packed = PackKit.Stall(parent, pos, rot);
            if (packed != null) return packed;
            var root = new GameObject("Stall");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wood = VillageLook.Lit(VillageLook.Wood, 0.22f);
            var cloth = VillageLook.Lit(VillageLook.RoofCoral, 0.28f);
            VillageLook.Box("Table", new Vector3(1.35f, 0.08f, 0.7f), wood, root.transform, new Vector3(0f, 0.72f, 0f));
            VillageLook.Box("LegL", new Vector3(0.08f, 0.7f, 0.08f), wood, root.transform, new Vector3(-0.55f, 0.35f, 0.22f));
            VillageLook.Box("LegR", new Vector3(0.08f, 0.7f, 0.08f), wood, root.transform, new Vector3(0.55f, 0.35f, 0.22f));
            var awn = VillageLook.Box("Cloth", new Vector3(1.5f, 0.06f, 1.05f), cloth, root.transform, new Vector3(0f, 1.55f, 0.12f));
            awn.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            VillageLook.Cylinder("PostL", 0.05f, 1.55f, wood, root.transform, new Vector3(-0.68f, 0.78f, 0.4f));
            VillageLook.Cylinder("PostR", 0.05f, 1.55f, wood, root.transform, new Vector3(0.68f, 0.78f, 0.4f));
            VillageLook.Sphere("FruitA", 0.18f, VillageLook.Flat(VillageLook.RoofCoral), root.transform, new Vector3(-0.28f, 0.88f, 0.05f));
            VillageLook.Sphere("FruitB", 0.16f, VillageLook.Flat(VillageLook.RoofTerracotta), root.transform, new Vector3(0.22f, 0.86f, -0.08f));
            VillageLook.Box("Crate", new Vector3(0.38f, 0.28f, 0.32f), wood, root.transform, new Vector3(0.42f, 0.9f, 0.1f));
            return root;
        }

        static void LipRing(Transform parent, float radius, float thickness, float height, float y, Material mat, string name)
        {
            const int n = 18;
            var span = radius * 2f * Mathf.PI / n + 0.04f;
            for (var i = 0; i < n; i++)
            {
                var a = i / (float)n * Mathf.PI * 2f;
                var go = VillageLook.Box($"{name}_{i}", new Vector3(thickness, height, span), mat, parent,
                    new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
                go.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                VillageLook.NoShadow(go);
            }
        }

        static void Wheel(Transform parent, Vector3 local)
        {
            var wood = VillageLook.Flat(VillageLook.Wood, 0.14f);
            var rim = VillageLook.Cylinder("Wheel", 0.38f, 0.1f, wood, parent, local);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static Color HexColor(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static float Hash(float n)
        {
            var s = Mathf.Sin(n * 12.9898f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }

    public class WalkCycle : MonoBehaviour
    {
        Transform _armL, _armR, _legL, _legR;
        public bool walking;
        public float speed = 7f;

        public void Bind(Transform armL, Transform armR, Transform legL, Transform legR)
        {
            _armL = armL;
            _armR = armR;
            _legL = legL;
            _legR = legR;
        }

        void Update()
        {
            var t = walking ? Time.time * speed : 0f;
            var a = walking ? Mathf.Sin(t) * 22f : 0f;
            if (_armL) _armL.localRotation = Quaternion.Euler(a, 0f, 12f);
            if (_armR) _armR.localRotation = Quaternion.Euler(-a, 0f, -12f);
            if (_legL) _legL.localRotation = Quaternion.Euler(-a * 0.8f, 0f, 0f);
            if (_legR) _legR.localRotation = Quaternion.Euler(a * 0.8f, 0f, 0f);
        }
    }
}
