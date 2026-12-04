using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Assembles Quaternius / KayKit / Kenney CC0 modules into houses, gates, and props.
    /// Returns null when the mesh is not imported yet so StylizedKit can fall back.
    /// </summary>
    public static class PackKit
    {
        public static GameObject House(Transform parent, Vector3 pos, Quaternion rot, Color wall, Color roof, string name, bool awning)
        {
            var home = PickHome(roof, name);
            if (home != null)
            {
                var go = PlaceFitted(home, parent, pos, rot, 4.4f, name);
                RecolorRoofWall(go, wall, roof);
                MaybeChimney(go.transform, roof);
                if (awning) MaybeAwning(go.transform);
                return go;
            }

            var doorWall = First("Wall_Plaster_Door_Round", "Wall_Plaster_Door_RoundInset", "Wall_Plaster_Door_Flat");
            var winWall = First("Wall_Plaster_Window_Wide_Round", "Wall_Plaster_Window_Thin_Round", "Wall_Plaster_Window_Wide_Flat");
            var side = First("Wall_Plaster_Straight", "Wall_Plaster_Straight_Base", "Wall_UnevenBrick_Straight");
            var roofMesh = First("Roof_RoundTiles_6x8", "Roof_RoundTiles_4x6", "Roof_RoundTiles_6x6", "Roof_Dormer_RoundTile");
            if (doorWall == null || roofMesh == null) return null;

            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            PlaceFitted(doorWall, root.transform, new Vector3(0f, 0f, 1.35f), Quaternion.identity, 3.2f, "Front");
            PlaceFitted(side ?? doorWall, root.transform, new Vector3(0f, 0f, -1.35f), Quaternion.Euler(0f, 180f, 0f), 3.2f, "Back");
            PlaceFitted(winWall ?? side ?? doorWall, root.transform, new Vector3(-1.45f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), 3.2f, "Left");
            PlaceFitted(winWall ?? side ?? doorWall, root.transform, new Vector3(1.45f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 3.2f, "Right");
            PlaceFitted(roofMesh, root.transform, new Vector3(0f, 2.35f, 0f), Quaternion.identity, 4.6f, "Roof");
            RecolorRoofWall(root, wall, roof);
            MaybeChimney(root.transform, roof);
            if (awning) MaybeAwning(root.transform);
            return root;
        }

        public static GameObject Gate(Transform parent, Vector3 pos, Quaternion rot)
        {
            var arch = First("Wall_Arch");
            var tower = First("tower-square-base", "tower-square");
            if (arch == null && tower == null) return null;

            var root = new GameObject("Gate");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            if (arch != null)
            {
                var go = PlaceFitted(arch, root.transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), 7.2f, "Arch");
                PaintSolid(go, VillageLook.Cream);
            }

            if (tower != null)
            {
                var l = PlaceFitted(tower, root.transform, new Vector3(-4.2f, 0f, 0f), Quaternion.identity, 4.8f, "TowerL");
                var r = PlaceFitted(tower, root.transform, new Vector3(4.2f, 0f, 0f), Quaternion.identity, 4.5f, "TowerR");
                PaintSolid(l, VillageLook.WallTan);
                PaintSolid(r, VillageLook.WallTanDeep);
            }

            return root;
        }

        public static void GateTowers(Transform root)
        {
            var tower = First("tower-square-base", "tower-square");
            if (tower == null) return;
            var l = PlaceFitted(tower, root, new Vector3(-3.9f, 0f, 0f), Quaternion.identity, 4.4f, "PackTowerL");
            var r = PlaceFitted(tower, root, new Vector3(3.9f, 0f, 0f), Quaternion.identity, 4.1f, "PackTowerR");
            PaintSolid(l, VillageLook.WallTan);
            PaintSolid(r, VillageLook.WallTanDeep);
        }

        public static GameObject Wagon(Transform parent, Vector3 pos, Quaternion rot)
        {
            var prefab = First("Prop_Wagon", "wheelbarrow");
            if (prefab == null) return null;
            return PlaceFitted(prefab, parent, pos, rot, 2.4f, "Cart");
        }

        public static GameObject Barrel(Transform parent, Vector3 pos)
        {
            var prefab = First("barrel", "Prop_Crate");
            if (prefab == null) return null;
            return PlaceFitted(prefab, parent, pos, Quaternion.Euler(0f, StylizedKit.Hash(pos.x) * 80f, 0f), 0.85f, "Barrel");
        }

        public static GameObject Banner(Transform parent, Vector3 pos)
        {
            var prefab = First("flag-banner-long", "flag-banner-short", "flag_red", "flag");
            if (prefab == null) return null;
            return PlaceFitted(prefab, parent, pos, Quaternion.identity, 2.6f, "Banner");
        }

        public static GameObject Cloud(Transform parent, Vector3 pos, float scale)
        {
            var prefab = First("cloud_big", "cloud_small");
            if (prefab == null) return null;
            var go = PlaceFitted(prefab, parent, pos, Quaternion.identity, scale * 6f, "Cloud");
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go;
        }

        public static GameObject PlaceFitted(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, float targetSize, string name)
        {
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = Vector3.one;
            VendorLoader.EnableShadowsAndStripHex(go);
            var b = Encapsulate(go);
            var max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (max > 0.001f) go.transform.localScale = Vector3.one * (targetSize / max);
            return go;
        }

        public static void RecolorRoofWall(GameObject root, Color wall, Color roof)
        {
            if (root == null) return;
            var rb = Encapsulate(root);
            var roofLine = rb.min.y + rb.size.y * 0.55f;
            var twoTone = Shader.Find("Neuralis/BuildingTwoTone");
            if (twoTone != null)
            {
                Texture map = null;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r.sharedMaterial == null) continue;
                    if (r.sharedMaterial.HasProperty("_BaseMap"))
                        map = r.sharedMaterial.GetTexture("_BaseMap");
                    if (map == null && r.sharedMaterial.mainTexture != null)
                        map = r.sharedMaterial.mainTexture;
                    if (map != null) break;
                }
                var mat = new Material(twoTone);
                mat.SetColor("_WallColor", wall);
                mat.SetColor("_RoofColor", roof);
                mat.SetFloat("_RoofLine", roofLine);
                mat.SetFloat("_UseTexture", map != null ? 1f : 0f);
                if (map != null)
                {
                    mat.SetTexture("_BaseMap", map);
                    mat.mainTexture = map;
                }
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r.name.ToLowerInvariant().Contains("hex")) continue;
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                return;
            }

            var wallMat = VillageLook.Flat(wall);
            var roofMat = VillageLook.Flat(roof);
            var wood = VillageLook.Flat(VillageLook.DoorWood, 0.12f);
            var trim = VillageLook.Flat(VillageLook.WallTanDeep);
            var glass = VillageLook.Lit(VillageLook.WindowGlass, 0.4f);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var key = (r.name + " " + (r.sharedMaterial != null ? r.sharedMaterial.name : "")).ToLowerInvariant();
                Material mat;
                if (key.Contains("door") || key.Contains("wood") || key.Contains("beam") || key.Contains("log"))
                    mat = wood;
                else if (key.Contains("window") || key.Contains("glass"))
                    mat = glass;
                else if (key.Contains("roof") || key.Contains("tile") || key.Contains("thatch") || key.Contains("shingle")
                         || r.bounds.center.y > roofLine)
                    mat = roofMat;
                else if (key.Contains("trim") || key.Contains("chimney") || key.Contains("stone"))
                    mat = trim;
                else
                    mat = wallMat;
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        public static void PaintSolid(GameObject root, Color color)
        {
            if (root == null) return;
            var mat = VillageLook.Flat(color);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        static GameObject PickHome(Color roof, string name)
        {
            var teal = roof.g > roof.r + 0.04f;
            var coral = roof.r > roof.g + 0.08f && roof.b > roof.g * 0.7f;
            if (teal)
                return First("building_home_A_green", "building_home_B_green", "building_home_B_blue");
            if (coral)
                return First("building_home_A_red", "building_home_B_red", "building_home_A_yellow");
            var h = StylizedKit.Hash(name.Length * 4.2f + roof.r);
            if (h > 0.5f)
                return First("building_home_A_yellow", "building_home_B_yellow", "building_home_A_red");
            return First("building_home_B_blue", "building_home_A_blue", "building_home_B_green");
        }

        static void MaybeChimney(Transform root, Color roof)
        {
            var chim = First("Prop_Chimney", "Prop_Chimney2");
            if (chim == null) return;
            PlaceFitted(chim, root, new Vector3(0.55f, 2.8f, -0.4f), Quaternion.identity, 0.7f, "Chimney");
        }

        static void MaybeAwning(Transform root)
        {
            var awn = First("Overhang_Plaster_Short", "Overhang_Roof_Plaster", "Overhang_Plaster_Long");
            if (awn == null) return;
            PlaceFitted(awn, root, new Vector3(0f, 1.6f, 1.5f), Quaternion.identity, 2.2f, "Awning");
        }

        static GameObject First(params string[] names)
        {
            foreach (var n in names)
            {
                var go = VendorLoader.Model(n);
                if (go != null) return go;
            }
            return null;
        }

        static Bounds Encapsulate(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
