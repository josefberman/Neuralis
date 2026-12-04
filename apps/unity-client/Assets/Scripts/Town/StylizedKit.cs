using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Procedural low-poly buildings matching the coral/teal village reference.
    /// Vendor meshes (KayKit / Kenney / Quaternius) are layered on as dressing.
    /// </summary>
    public static class StylizedKit
    {
        public static GameObject House(Transform parent, Vector3 pos, Quaternion rot, Color wall, Color roof, string name, bool awning = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            var wallMat = VillageLook.Lit(wall, 0.16f);
            var roofMat = VillageLook.Lit(roof, 0.22f);
            var trim = VillageLook.Lit(VillageLook.WindowFrame, 0.2f);
            var door = VillageLook.Lit(VillageLook.DoorWood, 0.28f);
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.65f);

            VillageLook.Box("Body", new Vector3(2.7f, 1.85f, 2.45f), wallMat, root.transform, new Vector3(0f, 0.92f, 0f));
            VillageLook.Box("Plinth", new Vector3(2.85f, 0.16f, 2.6f), VillageLook.Lit(VillageLook.CreamShadow, 0.12f), root.transform, new Vector3(0f, 0.08f, 0f));

            var roofGo = VillageLook.MeshObject("Roof", VillageLook.GablePrism(2.95f, 2.7f, 1.15f), roofMat, root.transform,
                new Vector3(0f, 1.82f, 0f), Quaternion.identity);
            roofGo.transform.localRotation = Quaternion.identity;

            VillageLook.Box("Chimney", new Vector3(0.28f, 0.7f, 0.28f), VillageLook.Lit(VillageLook.WallTanDeep, 0.2f),
                root.transform, new Vector3(0.7f, 2.55f, -0.35f));
            VillageLook.Box("Door", new Vector3(0.48f, 0.9f, 0.08f), door, root.transform, new Vector3(0f, 0.5f, 1.26f));
            Window(root.transform, new Vector3(-0.72f, 1.05f, 1.24f), glass, trim);
            Window(root.transform, new Vector3(0.72f, 1.05f, 1.24f), glass, trim);

            if (awning)
            {
                VillageLook.Box("Awning", new Vector3(2.2f, 0.08f, 0.85f), VillageLook.Lit(VillageLook.RoofCoral, 0.3f),
                    root.transform, new Vector3(0f, 1.42f, 1.45f));
                root.transform.Find("Awning").localRotation = Quaternion.Euler(-18f, 0f, 0f);
            }

            return root;
        }

        public static GameObject TownHall(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("TownHall");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wall = VillageLook.Lit(VillageLook.WallSand, 0.16f);
            var wallDeep = VillageLook.Lit(VillageLook.WallTanDeep, 0.16f);
            var roof = VillageLook.Lit(VillageLook.RoofCoral, 0.22f);
            var cream = VillageLook.Lit(VillageLook.Fountain, 0.14f);

            VillageLook.Box("Base", new Vector3(3.6f, 2.15f, 3.15f), wall, root.transform, new Vector3(0f, 1.08f, 0f));
            VillageLook.Box("Belt", new Vector3(3.7f, 0.22f, 3.25f), wallDeep, root.transform, new Vector3(0f, 1.55f, 0f));
            VillageLook.MeshObject("Roof", VillageLook.GablePrism(3.95f, 3.45f, 1.05f), roof, root.transform,
                new Vector3(0f, 2.18f, 0f), Quaternion.identity);

            Tower(root.transform, new Vector3(-1.55f, 0f, -0.9f), 1.15f, 3.6f, wall, roof);
            Tower(root.transform, new Vector3(1.55f, 0f, -0.9f), 1.15f, 3.2f, wall, VillageLook.Lit(VillageLook.RoofTeal, 0.22f));

            VillageLook.Box("Steps", new Vector3(2.1f, 0.22f, 0.7f), cream, root.transform, new Vector3(0f, 0.12f, 1.85f));
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.65f);
            var trim = VillageLook.Lit(VillageLook.WindowFrame, 0.2f);
            Window(root.transform, new Vector3(-0.85f, 1.2f, 1.6f), glass, trim, 0.42f, 0.7f);
            Window(root.transform, new Vector3(0.85f, 1.2f, 1.6f), glass, trim, 0.42f, 0.7f);
            VillageLook.Box("Door", new Vector3(0.7f, 1.15f, 0.1f), VillageLook.Lit(VillageLook.DoorWood, 0.28f),
                root.transform, new Vector3(0f, 0.7f, 1.6f));
            return root;
        }

        public static GameObject Library(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = House(parent, pos, rot, VillageLook.WallTan, VillageLook.RoofTeal, "Library");
            VillageLook.Box("Stack", new Vector3(1.4f, 0.35f, 0.35f), VillageLook.Lit(VillageLook.Cream, 0.2f),
                root.transform, new Vector3(0f, 1.7f, 1.2f));
            return root;
        }

        public static GameObject Cafe(Transform parent, Vector3 pos, Quaternion rot)
        {
            return House(parent, pos, rot, VillageLook.WallSand, VillageLook.RoofTerracotta, "Cafe", awning: true);
        }

        public static GameObject Workshop(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = House(parent, pos, rot, VillageLook.WallGray, VillageLook.RoofSlate, "Workshop");
            VillageLook.Box("Crate", new Vector3(0.7f, 0.55f, 0.7f), VillageLook.Lit(VillageLook.Wood, 0.35f),
                root.transform, new Vector3(1.7f, 0.28f, 1.1f));
            VillageLook.Cylinder("Stack", 0.16f, 1.3f, VillageLook.Lit(HexColor(0x3F3F46), 0.3f),
                root.transform, new Vector3(1.15f, 2.55f, -0.4f));
            return root;
        }

        public static GameObject Fountain(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Fountain");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var stone = VillageLook.Lit(VillageLook.Fountain, 0.28f);
            var water = VillageLook.WaterMat();

            VillageLook.Cylinder("Plinth", 2.55f, 0.22f, stone, root.transform, new Vector3(0f, 0.11f, 0f));
            VillageLook.Cylinder("Basin", 2.15f, 0.42f, stone, root.transform, new Vector3(0f, 0.32f, 0f));
            VillageLook.Cylinder("WaterOuter", 1.92f, 0.08f, water, root.transform, new Vector3(0f, 0.46f, 0f));
            VillageLook.Cylinder("Inner", 0.95f, 0.95f, stone, root.transform, new Vector3(0f, 0.72f, 0f));
            VillageLook.Cylinder("Bowl", 1.15f, 0.22f, stone, root.transform, new Vector3(0f, 1.18f, 0f));
            VillageLook.Cylinder("WaterInner", 0.92f, 0.06f, water, root.transform, new Vector3(0f, 1.28f, 0f));
            VillageLook.Cylinder("Spout", 0.28f, 0.35f, stone, root.transform, new Vector3(0f, 1.45f, 0f));

            CubeTree(root.transform, Vector3.up * 1.55f, 1f);
            return root;
        }

        public static GameObject CubeTree(Transform parent, Vector3 localPos, float scale)
        {
            var root = new GameObject("CubeTree");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localScale = Vector3.one * scale;
            var trunk = VillageLook.Lit(VillageLook.Wood, 0.2f);
            VillageLook.Box("Trunk", new Vector3(0.28f, 0.7f, 0.28f), trunk, root.transform, new Vector3(0f, 0.2f, 0f));

            var n = 86;
            for (var i = 0; i < n; i++)
            {
                var h = Hash(i * 19.17f + 3.1f);
                var h2 = Hash(i * 7.7f + 11.3f);
                var h3 = Hash(i * 13.9f + 0.7f);
                var yaw = h * Mathf.PI * 2f;
                var pitch = (h2 - 0.35f) * 1.4f;
                var r = 0.15f + h3 * 1.15f;
                var y = 0.55f + Mathf.Abs(Mathf.Sin(h2 * 6.2f)) * 1.7f + h * 0.4f;
                var leaf = Color.Lerp(VillageLook.LeafA, Color.Lerp(VillageLook.LeafB, VillageLook.LeafC, h2), h);
                var size = 0.16f + h3 * 0.22f;
                var cube = VillageLook.Box($"Leaf_{i}", Vector3.one * size, VillageLook.Lit(leaf, 0.12f),
                    root.transform, new Vector3(Mathf.Cos(yaw) * r * Mathf.Cos(pitch), y, Mathf.Sin(yaw) * r * Mathf.Cos(pitch)));
                cube.transform.localRotation = Quaternion.Euler(h * 50f, h2 * 80f, h3 * 40f);
            }
            return root;
        }

        public static GameObject Lamp(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Lamp");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var teal = VillageLook.Lit(VillageLook.LampTeal, 0.35f);
            VillageLook.Cylinder("Pole", 0.07f, 2.1f, teal, root.transform, new Vector3(0f, 1.05f, 0f));
            VillageLook.Box("Head", new Vector3(0.32f, 0.38f, 0.32f), VillageLook.Lit(VillageLook.Cream, 0.7f),
                root.transform, new Vector3(0f, 2.2f, 0f));
            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.92f, 0.72f);
            light.range = 8f;
            light.intensity = 0f;
            return root;
        }

        public static GameObject Bench(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Bench");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var mat = VillageLook.Lit(VillageLook.RoofTeal, 0.22f);
            VillageLook.Box("Seat", new Vector3(1.35f, 0.14f, 0.42f), mat, root.transform, new Vector3(0f, 0.38f, 0f));
            VillageLook.Box("LegL", new Vector3(0.12f, 0.36f, 0.42f), mat, root.transform, new Vector3(-0.52f, 0.18f, 0f));
            VillageLook.Box("LegR", new Vector3(0.12f, 0.36f, 0.42f), mat, root.transform, new Vector3(0.52f, 0.18f, 0f));
            return root;
        }

        public static GameObject BannerPole(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Banner");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            VillageLook.Cylinder("Pole", 0.05f, 2.4f, VillageLook.Lit(VillageLook.Wood, 0.25f), root.transform, new Vector3(0f, 1.2f, 0f));
            VillageLook.Box("Cloth", new Vector3(0.55f, 1.1f, 0.06f), VillageLook.Lit(VillageLook.Banner, 0.35f),
                root.transform, new Vector3(0.32f, 1.55f, 0f));
            return root;
        }

        public static GameObject Cart(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Cart");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wood = VillageLook.Lit(VillageLook.Wood, 0.3f);
            VillageLook.Box("Bed", new Vector3(1.6f, 0.16f, 1.05f), wood, root.transform, new Vector3(0f, 0.55f, 0f));
            VillageLook.Box("RailL", new Vector3(1.6f, 0.45f, 0.08f), wood, root.transform, new Vector3(0f, 0.78f, -0.5f));
            VillageLook.Box("RailR", new Vector3(1.6f, 0.45f, 0.08f), wood, root.transform, new Vector3(0f, 0.78f, 0.5f));
            Wheel(root.transform, new Vector3(-0.55f, 0.38f, 0.58f));
            Wheel(root.transform, new Vector3(-0.55f, 0.38f, -0.58f));
            Wheel(root.transform, new Vector3(0.55f, 0.38f, 0.58f));
            Wheel(root.transform, new Vector3(0.55f, 0.38f, -0.58f));
            VillageLook.Cylinder("BarrelA", 0.32f, 0.7f, VillageLook.Lit(HexColor(0x8B5A2B), 0.35f),
                root.transform, new Vector3(0.15f, 0.95f, 0.15f));
            VillageLook.Cylinder("BarrelB", 0.28f, 0.6f, VillageLook.Lit(HexColor(0x7A4A22), 0.35f),
                root.transform, new Vector3(-0.35f, 0.9f, -0.1f));
            return root;
        }

        public static GameObject GateArch(Transform parent, Vector3 pos, Quaternion rot)
        {
            var root = new GameObject("Gate");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            var wall = VillageLook.Lit(VillageLook.WallTan, 0.16f);
            var deep = VillageLook.Lit(VillageLook.WallTanDeep, 0.16f);
            VillageLook.Box("Left", new Vector3(1.1f, 3.4f, 1.4f), wall, root.transform, new Vector3(-1.7f, 1.7f, 0f));
            VillageLook.Box("Right", new Vector3(1.1f, 3.4f, 1.4f), wall, root.transform, new Vector3(1.7f, 1.7f, 0f));
            VillageLook.Box("Top", new Vector3(4.5f, 0.7f, 1.5f), deep, root.transform, new Vector3(0f, 3.5f, 0f));
            VillageLook.Box("CrenL", new Vector3(0.55f, 0.45f, 1.5f), wall, root.transform, new Vector3(-1.9f, 4.05f, 0f));
            VillageLook.Box("CrenR", new Vector3(0.55f, 0.45f, 1.5f), wall, root.transform, new Vector3(1.9f, 4.05f, 0f));
            return root;
        }

        public static GameObject FlowerPatch(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Flowers");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var dirt = VillageLook.Lit(HexColor(0x6B4F32), 0.15f);
            VillageLook.Box("Bed", new Vector3(1.1f, 0.12f, 0.7f), dirt, root.transform, new Vector3(0f, 0.06f, 0f));
            for (var i = 0; i < 7; i++)
            {
                var h = Hash(i * 8.3f + pos.x);
                var col = Color.Lerp(VillageLook.RoofCoral, VillageLook.RoofTerracotta, h);
                VillageLook.Box($"Bloom_{i}", new Vector3(0.12f, 0.12f, 0.12f), VillageLook.Lit(col, 0.2f),
                    root.transform, new Vector3((h - 0.5f) * 0.8f, 0.18f, (Hash(i * 3.7f) - 0.5f) * 0.45f));
            }
            return root;
        }

        public static GameObject Humanoid(Transform parent, Vector3 pos, Color tunic, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var skin = VillageLook.Lit(new Color(0.92f, 0.78f, 0.66f), 0.25f);
            var cloth = VillageLook.Lit(tunic, 0.22f);
            var dark = VillageLook.Lit(Color.Lerp(tunic, Color.black, 0.45f), 0.22f);
            VillageLook.Box("Pelvis", new Vector3(0.38f, 0.18f, 0.22f), cloth, root.transform, new Vector3(0f, 0.72f, 0f));
            VillageLook.Box("Torso", new Vector3(0.42f, 0.5f, 0.24f), cloth, root.transform, new Vector3(0f, 1.05f, 0f));
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            head.transform.localScale = Vector3.one * 0.32f;
            head.GetComponent<Renderer>().sharedMaterial = skin;
            Object.Destroy(head.GetComponent<Collider>());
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
            VillageLook.MeshObject("TowerRoof", VillageLook.GablePrism(size + 0.2f, size + 0.2f, 0.55f), roof, parent,
                local + Vector3.up * (height + 0.22f), Quaternion.identity);
        }

        static void Window(Transform parent, Vector3 pos, Material glass, Material frame, float w = 0.38f, float h = 0.48f)
        {
            VillageLook.Box("Frame", new Vector3(w + 0.08f, h + 0.08f, 0.07f), frame, parent, pos);
            VillageLook.Box("Glass", new Vector3(w, h, 0.05f), glass, parent, pos + Vector3.forward * 0.02f);
        }

        static void Wheel(Transform parent, Vector3 local)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Wheel";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localScale = new Vector3(0.72f, 0.05f, 0.72f);
            go.GetComponent<Renderer>().sharedMaterial = VillageLook.Lit(VillageLook.CreamShadow, 0.2f);
            Object.Destroy(go.GetComponent<Collider>());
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
