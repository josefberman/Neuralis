using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Neuralis
{
    /// <summary>
    /// Builds the 19×19 Neuralis map as a stylized low-poly village.
    /// Prefabs from KayKit / Kenney / Quaternius are used when imported;
    /// otherwise StylizedKit matches the coral/teal reference.
    /// </summary>
    public class TownBuilder : MonoBehaviour
    {
        [Header("KayKit Medieval Hexagon (optional — auto-wired if present)")]
        public GameObject houseRed;
        public GameObject houseGreen;
        public GameObject houseBlue;
        public GameObject houseYellow;
        public GameObject townHallPrefab;
        public GameObject libraryPrefab;
        public GameObject cafePrefab;
        public GameObject workshopPrefab;
        public GameObject wellPrefab;
        public GameObject treePrefab;
        public GameObject roundedTreePrefab;
        public GameObject cubeTreePrefab;
        public GameObject lampPrefab;
        public GameObject barrelPrefab;
        public GameObject benchPrefab;
        public GameObject bannerPrefab;
        public GameObject gatePrefab;

        [Header("Scale")]
        public float buildingScale = 1f;
        public float vendorBuildingScale = 2.6f;
        public float treeScale = 1.35f;
        public float residentDoorHeight = 0.9f;

        Transform _root;
        bool _staticBuilt;
        bool _wired;
        readonly Dictionary<string, Transform> _places = new();
        readonly Dictionary<string, GameObject> _nameplates = new();
        readonly List<Light> _lamps = new();
        readonly List<(Renderer renderer, Material day)> _dayRoofs = new();
        bool _roofsCached;
        Transform _stars;
        Material _cobbleMat;
        Material _grassMat;

        public IReadOnlyList<Light> Lamps => _lamps;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _nameplates.Count == 0) return;
            foreach (var kv in _nameplates)
            {
                if (kv.Value == null) continue;
                var p = kv.Value.transform.position;
                var to = p - cam.transform.position;
                if (to.sqrMagnitude > 0.01f)
                    kv.Value.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            }
        }

        public void EnsureWorld(WorldSnapshot world)
        {
            if (world?.map == null) return;
            WireVendor();
            if (_root == null)
            {
                var go = new GameObject("Town");
                _root = go.transform;
            }

            if (!_staticBuilt)
            {
                BuildGround(world.map);
                ScatterNature(world.map);
                DressPlaza(world.map);
                _staticBuilt = true;
            }

            SyncPlaces(world.places);
            RefreshNameplates(world);
        }

        public Transform PlaceRoot(string id)
        {
            _places.TryGetValue(id, out var t);
            return t;
        }

        public void SetNightWindows(bool night)
        {
            if (_root == null) return;
            var glow = night ? VillageLook.WindowNight : VillageLook.WindowGlass;
            var paneGlow = VillageLook.Emissive(new Color(1f, 0.86f, 0.45f), 3.4f);
            var lampGlow = VillageLook.Emissive(new Color(1f, 0.90f, 0.62f), 4.2f);
            foreach (var r in _root.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.name.ToLowerInvariant();
                var isPane = n == "windowpane";
                var isHead = n == "lamphead";
                if (!isPane && !isHead) continue;
                if (night)
                {
                    r.sharedMaterial = isHead ? lampGlow : paneGlow;
                }
                else
                {
                    r.sharedMaterial = VillageLook.Lit(glow, 0.35f);
                }
            }
            foreach (Transform t in _root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Cloud") t.gameObject.SetActive(false);
                if (t.name == "LampPool") t.gameObject.SetActive(night);
            }
            if (_stars != null) _stars.gameObject.SetActive(night);
            TintRoofs(night);
            if (_grassMat != null)
            {
                var g = night ? VillageLook.GrassA * 0.12f : VillageLook.GrassA;
                g.a = 1f;
                _grassMat.color = g;
                if (_grassMat.HasProperty("_BaseColor")) _grassMat.SetColor("_BaseColor", g);
            }
            if (_cobbleMat != null)
            {
                var c = night ? new Color(0.18f, 0.19f, 0.24f, 1f) : VillageLook.Cream;
                _cobbleMat.color = c;
                if (_cobbleMat.HasProperty("_BaseColor")) _cobbleMat.SetColor("_BaseColor", c);
            }
            foreach (var l in _lamps)
            {
                if (l == null) continue;
                l.enabled = night;
                l.intensity = night ? 3.4f : 0f;
                l.range = night ? 6.5f : 6f;
                l.color = new Color(1f, 0.82f, 0.48f);
                l.shadows = LightShadows.None;
            }
            foreach (var place in _places.Values)
            {
                if (place == null) continue;
                var lamp = place.Find("WindowGlow");
                if (lamp != null) lamp.gameObject.SetActive(false);
            }
        }

        void WireVendor()
        {
            if (_wired) return;
            _wired = true;
            cubeTreePrefab ??= VendorLoader.Model("tree_blocks") ?? VendorLoader.Model("tree_blocks.fbx");
            roundedTreePrefab ??= VendorLoader.Model("tree_pineRoundA")
                ?? VendorLoader.Model("tree_pineRoundB")
                ?? VendorLoader.Model("tree_oak")
                ?? VendorLoader.Model("tree_fat");
            treePrefab ??= VendorLoader.Model("tree_default") ?? VendorLoader.Model("tree_simple") ?? roundedTreePrefab;
            lampPrefab ??= VendorLoader.Model("tree-small"); // unused fallback
            barrelPrefab ??= VendorLoader.Model("barrel");
            bannerPrefab ??= VendorLoader.Model("flag-banner-long") ?? VendorLoader.Model("flag_red");
            gatePrefab ??= VendorLoader.Model("gate") ?? VendorLoader.Model("wall-narrow-gate") ?? VendorLoader.Model("tower-square-arch");
        }

        void BuildGround(TownMap map)
        {
            var ground = new GameObject("Ground").transform;
            ground.SetParent(_root, false);

            _grassMat = VillageLook.Flat(VillageLook.GrassA);
            _cobbleMat = VillageLook.CobbleMat();

            var gw = map.width * TownCoords.TileSize;
            var gh = map.height * TownCoords.TileSize;
            VillageLook.Box("Grass", new Vector3(gw + 28f, 0.06f, gh + 28f), _grassMat, ground,
                new Vector3(gw * 0.5f, -0.04f, gh * 0.5f));

            // Thin box so the top face always receives lighting (quads were backface-culled).
            var inner = 15f * TownCoords.TileSize;
            var cobble = VillageLook.Box("Cobble", new Vector3(inner, 0.05f, inner), _cobbleMat, ground,
                new Vector3(gw * 0.5f, 0.02f, gh * 0.5f));
            VillageLook.NoShadow(cobble);

            for (var y = 0; y < map.height; y++)
            {
                for (var x = 0; x < map.width; x++)
                {
                    if (TownCoords.TerrainAt(map, x, y) != "water") continue;
                    StylizedKit.Fountain(ground, TownCoords.TileWorld(x, y));
                }
            }
        }

        void ScatterNature(TownMap map)
        {
            var n = 0;
            for (var y = 0; y < map.height; y++)
            {
                for (var x = 0; x < map.width; x++)
                {
                    if (TownCoords.TerrainAt(map, x, y) != "grass") continue;
                    var edge = x <= 2 || y <= 2 || x >= map.width - 3 || y >= map.height - 3;
                    if (!edge) continue;
                    var h = StylizedKit.Hash(x * 13.7f + y * 8.1f);
                    if (h < 0.32f) continue;
                    var pos = TownCoords.TileWorld(x, y);
                    pos.x += (StylizedKit.Hash(x + 3.1f) - 0.5f) * 1.2f;
                    pos.z += (StylizedKit.Hash(y + 7.7f) - 0.5f) * 1.2f;
                    var rot = Quaternion.Euler(0f, h * 360f, 0f);
                    StylizedKit.RoundedTree(_root, pos, 1.2f + h * 0.55f);
                }
            }
        }

        void DressPlaza(TownMap map)
        {
            var plaza = TownCoords.TileWorld(9, 9);
            StylizedKit.Bench(_root, plaza + new Vector3(-3.4f, 0f, 1.6f), Quaternion.Euler(0f, 90f, 0f));
            StylizedKit.Bench(_root, plaza + new Vector3(3.4f, 0f, -0.4f), Quaternion.Euler(0f, -90f, 0f));
            StylizedKit.Bench(_root, plaza + new Vector3(0.8f, 0f, -3.2f), Quaternion.identity);

            void AddLamp(Vector3 p)
            {
                var go = StylizedKit.Lamp(_root, p);
                var light = go.GetComponentInChildren<Light>(true);
                if (light != null) _lamps.Add(light);
            }
            AddLamp(plaza + new Vector3(5.6f, 0f, 4.2f));
            AddLamp(plaza + new Vector3(-6.2f, 0f, -3.4f));
            AddLamp(plaza + new Vector3(5.2f, 0f, 12.4f));
            AddLamp(plaza + new Vector3(-5.4f, 0f, 12.8f));
            AddLamp(plaza + new Vector3(4.8f, 0f, -6.4f));
            AddLamp(plaza + new Vector3(-5.0f, 0f, 18.2f));
            AddLamp(plaza + new Vector3(5.4f, 0f, 18.6f));
            AddLamp(plaza + new Vector3(-4.6f, 0f, 4.6f));

            if (PackKit.Banner(_root, plaza + new Vector3(6.4f, 0f, 5.5f)) == null)
                StylizedKit.BannerPole(_root, plaza + new Vector3(6.4f, 0f, 5.5f));
            if (PackKit.Banner(_root, plaza + new Vector3(-5.8f, 0f, 10.2f)) == null)
                StylizedKit.BannerPole(_root, plaza + new Vector3(-5.8f, 0f, 10.2f));
            StylizedKit.Cart(_root, plaza + new Vector3(10.6f, 0f, 6.8f), Quaternion.Euler(0f, -25f, 0f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(-6.8f, 0f, 2.4f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(4.8f, 0f, -5.2f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(5.4f, 0f, 8.6f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(-5.2f, 0f, 8.0f));
            DressStreetFillers();

            if (PackKit.Barrel(_root, plaza + new Vector3(7.4f, 0f, -1.2f)) == null && barrelPrefab != null)
                VendorLoader.Instantiate(barrelPrefab, plaza + new Vector3(7.4f, 0f, -1.2f), Quaternion.identity, _root, 1.2f, "Barrel");
            PackKit.Barrel(_root, plaza + new Vector3(8.1f, 0f, -0.6f));

            var gatePos = TownCoords.TileWorld(9, 15);
            StylizedKit.GateArch(_root, gatePos, Quaternion.identity);
            ScatterStars();
        }

        void TintRoofs(bool night)
        {
            if (_root == null) return;
            if (!_roofsCached)
            {
                _dayRoofs.Clear();
                foreach (var r in _root.GetComponentsInChildren<Renderer>(true))
                {
                    var n = r.name.ToLowerInvariant();
                    if (!(n.Contains("roof") || n == "ridge" || n.Contains("awning") || n.Contains("thatch") || n.Contains("shingle")))
                        continue;
                    _dayRoofs.Add((r, r.sharedMaterial));
                }
                _roofsCached = true;
            }

            foreach (var (r, day) in _dayRoofs)
            {
                if (r == null) continue;
                if (!night)
                {
                    r.sharedMaterial = day;
                    continue;
                }

                var src = day != null && day.HasProperty("_BaseColor") ? day.GetColor("_BaseColor") : (day != null ? day.color : VillageLook.RoofCoral);
                var lum = src.r * 0.3f + src.g * 0.5f + src.b * 0.2f;
                var cool = new Color(lum * 0.82f + 0.05f, lum * 0.84f + 0.06f, lum * 0.88f + 0.08f, 1f);
                var nightCol = Color.Lerp(src, cool, 0.74f) * 0.72f;
                nightCol.a = 1f;
                r.sharedMaterial = VillageLook.Flat(nightCol, 0.04f);
            }
        }

        void ScatterStars()
        {
            if (_stars != null) return;
            var root = new GameObject("Stars");
            _stars = root.transform;
            _stars.SetParent(_root, false);
            // Skybox shader draws the stars; world spheres fought the iso frustum.
            _stars.gameObject.SetActive(false);
        }

        void DressStreetFillers()
        {
            var occupied = new HashSet<string>
            {
                "9,9", "9,15", "9,4", "13,4", "13,8", "5,8",
                "4,4", "6,4", "4,6", "6,6", "12,6", "14,6",
                "4,10", "6,12", "10,12", "14,12", "4,14", "14,14",
            };
            var spots = new (int x, int y, float yaw, Color wall, Color roof, bool awning)[]
            {
                (7, 9, 90f, VillageLook.WallTan, VillageLook.RoofCoral, true),
                (7, 10, 90f, VillageLook.WallSand, VillageLook.RoofTeal, false),
                (7, 11, 90f, VillageLook.WallTan, VillageLook.RoofCoral, true),
                (7, 12, 90f, VillageLook.WallGray, VillageLook.RoofTerracotta, false),
                (7, 13, 90f, VillageLook.WallTan, VillageLook.RoofTeal, true),
                (7, 14, 90f, VillageLook.WallSand, VillageLook.RoofCoral, false),
                (11, 9, -90f, VillageLook.WallSand, VillageLook.RoofTeal, false),
                (11, 10, -90f, VillageLook.WallTan, VillageLook.RoofCoral, true),
                (11, 11, -90f, VillageLook.WallTan, VillageLook.RoofTerracotta, false),
                (11, 12, -90f, VillageLook.WallGray, VillageLook.RoofTeal, true),
                (11, 13, -90f, VillageLook.WallSand, VillageLook.RoofCoral, false),
                (11, 14, -90f, VillageLook.WallTan, VillageLook.RoofTeal, true),
            };
            var n = 0;
            foreach (var s in spots)
            {
                if (occupied.Contains($"{s.x},{s.y}")) continue;
                var pos = TownCoords.TileWorld(s.x, s.y);
                if (Mathf.Approximately(s.yaw, 90f)) pos.x += 2.35f;
                else if (Mathf.Approximately(s.yaw, -90f)) pos.x -= 2.35f;
                StylizedKit.House(_root, pos, Quaternion.Euler(0f, s.yaw, 0f), s.wall, s.roof, $"Filler_{n++}", s.awning, streetFront: true);
            }

            var plaza = TownCoords.TileWorld(9, 9);
            StylizedKit.Stall(_root, plaza + new Vector3(-4.6f, 0f, 3.4f), Quaternion.Euler(0f, 90f, 0f));
            StylizedKit.Stall(_root, plaza + new Vector3(4.8f, 0f, 5.1f), Quaternion.Euler(0f, -90f, 0f));
            StylizedKit.Stall(_root, plaza + new Vector3(-4.2f, 0f, 8.6f), Quaternion.Euler(0f, 90f, 0f));
            if (PackKit.Banner(_root, plaza + new Vector3(-4.9f, 0f, 6.4f)) == null)
                StylizedKit.BannerPole(_root, plaza + new Vector3(-4.9f, 0f, 6.4f));
            if (PackKit.Banner(_root, plaza + new Vector3(5.1f, 0f, 9.2f)) == null)
                StylizedKit.BannerPole(_root, plaza + new Vector3(5.1f, 0f, 9.2f));
        }

        void SyncPlaces(Place[] places)
        {
            if (places == null) return;
            foreach (var place in places)
            {
                if (place == null || _places.ContainsKey(place.id)) continue;
                if (place.kind == "park") continue;
                var rot = FaceRoad(place.tile);
                var pos = TownCoords.TileWorld(place.tile);
                var yaw = rot.eulerAngles.y;
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 8f) pos.x += 1.4f;
                else if (Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 8f) pos.x -= 1.4f;
                else if (Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 8f) pos.z += 1.1f;
                else if (Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) < 8f) pos.z -= 1.1f;
                var root = BuildStylized(place, pos, rot).transform;
                EnsurePlaceCollider(root);
                _places[place.id] = root;
            }
        }

        static void EnsurePlaceCollider(Transform root)
        {
            if (root == null) return;
            var box = root.GetComponent<BoxCollider>();
            if (box == null) box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.35f, 0f);
            box.size = new Vector3(3.4f, 2.8f, 3.4f);
        }

        public bool TryPickPlace(Ray ray, out string placeId)
        {
            placeId = null;
            if (!Physics.Raycast(ray, out var hit, 400f)) return false;
            var t = hit.collider != null ? hit.collider.transform : null;
            while (t != null)
            {
                foreach (var kv in _places)
                {
                    if (kv.Value == t)
                    {
                        placeId = kv.Key;
                        return true;
                    }
                }
                t = t.parent;
            }
            return false;
        }

        public Vector3 PlaceWorld(string id)
        {
            return _places.TryGetValue(id, out var t) && t != null ? t.position : Vector3.zero;
        }

        void RefreshNameplates(WorldSnapshot world)
        {
            if (world?.places == null) return;
            var cam = Camera.main;
            var named = new HashSet<string>();
            foreach (var place in world.places)
            {
                if (place == null || place.kind != "house") continue;
                if (!_places.TryGetValue(place.id, out var root) || root == null) continue;
                string label = null;
                if (world.residents != null)
                {
                    foreach (var r in world.residents)
                    {
                        if (r == null || r.kind != "agent") continue;
                        if (r.homePlaceId != place.id) continue;
                        label = r.name;
                        break;
                    }
                }
                if (string.IsNullOrEmpty(label)) continue;
                named.Add(place.id);
                var plate = EnsureNameplate(place.id, root);
                var tmp = plate.GetComponentInChildren<TMPro.TMP_Text>();
                if (tmp != null) tmp.text = label;
                var head = root.position + Vector3.up * 3.15f;
                plate.transform.position = head;
                if (cam != null)
                    plate.transform.rotation = Quaternion.LookRotation(head - cam.transform.position, Vector3.up);
            }
            var drop = new List<string>();
            foreach (var kv in _nameplates)
            {
                if (named.Contains(kv.Key)) continue;
                if (kv.Value != null)
                {
                    if (Application.isPlaying) Object.Destroy(kv.Value);
                    else Object.DestroyImmediate(kv.Value);
                }
                drop.Add(kv.Key);
            }
            foreach (var id in drop) _nameplates.Remove(id);
        }

        GameObject EnsureNameplate(string id, Transform house)
        {
            if (_nameplates.TryGetValue(id, out var existing) && existing != null) return existing;
            var go = new GameObject("Nameplate", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(_root, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = false;
            canvas.sortingOrder = 8;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 36f);
            rt.localScale = Vector3.one * 0.012f;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = VillageChrome.Round(true);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = new Color(0.10f, 0.08f, 0.12f, 0.82f);
            img.raycastTarget = false;
            var label = VillageChrome.Label(go.transform, "N", "", 16, Color.white, TextAnchor.MiddleCenter);
            VillageChrome.Stretch(label.rectTransform, 8, 4, 8, 4);
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            _nameplates[id] = go;
            return go;
        }

        GameObject BuildStylized(Place place, Vector3 pos, Quaternion rot)
        {
            return place.kind switch
            {
                "town_hall" => StylizedKit.House(_root, pos, rot, VillageLook.WallTan, VillageLook.RoofCoral, place.id),
                "library" => StylizedKit.Library(_root, pos, rot),
                "cafe" => StylizedKit.Cafe(_root, pos, rot),
                "workshop" => StylizedKit.Workshop(_root, pos, rot),
                _ => StylizedKit.House(_root, pos, rot, WallFor(place), RoofFor(place), place.id),
            };
        }

        static Color RoofFor(Place place)
        {
            var h = StylizedKit.Hash(place.id.Length * 9.1f + place.tile.x);
            if (place.kind == "library") return VillageLook.RoofTeal;
            if (place.kind == "cafe") return VillageLook.RoofCoral;
            if (place.kind == "workshop") return VillageLook.RoofSlate;
            if (place.kind == "town_hall") return VillageLook.RoofCoral;
            if (h > 0.66f) return VillageLook.RoofTeal;
            if (h > 0.33f) return VillageLook.RoofCoral;
            return VillageLook.RoofTerracotta;
        }

        static Color WallFor(Place place)
        {
            var h = StylizedKit.Hash(place.id.Length * 4.7f + place.tile.y);
            if (h > 0.7f) return VillageLook.WallGray;
            if (h > 0.4f) return VillageLook.WallSand;
            return VillageLook.WallTan;
        }

        static Quaternion FaceRoad(Vec2 tile)
        {
            var tx = Mathf.RoundToInt(tile.x);
            var ty = Mathf.RoundToInt(tile.y);
            if (IsRoadAxis(ty + 1)) return Quaternion.identity;
            if (IsRoadAxis(ty - 1)) return Quaternion.Euler(0f, 180f, 0f);
            if (IsRoadAxis(tx + 1)) return Quaternion.Euler(0f, -90f, 0f);
            if (IsRoadAxis(tx - 1)) return Quaternion.Euler(0f, 90f, 0f);
            return Quaternion.identity;
        }

        static bool IsRoadAxis(int v) => v is 3 or 7 or 11 or 15;
    }
}
