using System.Collections.Generic;
using UnityEngine;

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
        readonly List<Light> _lamps = new();
        Material _cobbleMat;
        Material _grassMat;

        public IReadOnlyList<Light> Lamps => _lamps;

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
            var paneGlow = VillageLook.Emissive(VillageLook.WindowNight, 6.5f);
            var lampGlow = VillageLook.Emissive(new Color(1f, 0.86f, 0.52f), 8f);
            foreach (var r in _root.GetComponentsInChildren<Renderer>())
            {
                var n = r.name.ToLowerInvariant();
                var isPane = n.Contains("glass") || n.Contains("windowpane");
                var isHead = n.Contains("head") || n.Contains("lamphead");
                if (!isPane && !isHead) continue;
                if (night)
                {
                    r.sharedMaterial = isHead ? lampGlow : paneGlow;
                }
                else
                {
                    r.material.color = glow;
                    if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", glow);
                    if (r.material.HasProperty("_EmissionColor"))
                    {
                        r.material.SetColor("_EmissionColor", Color.black);
                        r.material.DisableKeyword("_EMISSION");
                    }
                }
            }
            foreach (Transform t in _root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Cloud") t.gameObject.SetActive(!night);
            }
            foreach (var l in _lamps)
            {
                l.intensity = night ? 18f : 0f;
                l.range = night ? 16f : 8f;
                l.color = new Color(1f, 0.72f, 0.38f);
                l.shadows = LightShadows.Soft;
            }
            foreach (var place in _places.Values)
            {
                if (place == null) continue;
                var lamp = place.Find("WindowGlow");
                Light light;
                if (lamp == null)
                {
                    var go = new GameObject("WindowGlow");
                    go.transform.SetParent(place, false);
                    go.transform.localPosition = new Vector3(0f, 1.55f, 0.9f);
                    light = go.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.range = 7f;
                    light.shadows = LightShadows.None;
                }
                else light = lamp.GetComponent<Light>();
                light.color = new Color(1f, 0.72f, 0.32f);
                light.intensity = 0f;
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

            var lampA = StylizedKit.Lamp(_root, plaza + new Vector3(5.6f, 0f, 4.2f));
            var lampB = StylizedKit.Lamp(_root, plaza + new Vector3(-6.2f, 0f, -3.4f));
            var lampC = StylizedKit.Lamp(_root, plaza + new Vector3(5.2f, 0f, 12.4f));
            var lampD = StylizedKit.Lamp(_root, plaza + new Vector3(-5.4f, 0f, 12.8f));
            _lamps.Add(lampA.GetComponent<Light>());
            _lamps.Add(lampB.GetComponent<Light>());
            _lamps.Add(lampC.GetComponent<Light>());
            _lamps.Add(lampD.GetComponent<Light>());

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

            StylizedKit.Cloud(_root, new Vector3(22f, 14.5f, 56f), 1.6f);
            StylizedKit.Cloud(_root, new Vector3(40f, 15.2f, 62f), 1.45f);
            StylizedKit.Cloud(_root, new Vector3(14f, 13.8f, 52f), 1.3f);
            StylizedKit.Cloud(_root, new Vector3(32f, 16.0f, 66f), 1.7f);
            StylizedKit.Cloud(_root, new Vector3(46f, 14.6f, 58f), 1.35f);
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
                _places[place.id] = root;
            }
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
