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
            var glow = night ? VillageLook.WindowNight : VillageLook.WindowGlass;
            foreach (var kv in _places)
            {
                foreach (var r in kv.Value.GetComponentsInChildren<Renderer>())
                {
                    if (!r.name.Contains("Glass")) continue;
                    r.material.color = glow;
                    if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", glow);
                    if (r.material.HasProperty("_EmissionColor"))
                    {
                        r.material.SetColor("_EmissionColor", night ? glow * 1.4f : Color.black);
                        if (night) r.material.EnableKeyword("_EMISSION");
                        else r.material.DisableKeyword("_EMISSION");
                    }
                }
            }
            foreach (var l in _lamps) l.intensity = night ? 1.6f : 0f;
        }

        void WireVendor()
        {
            if (_wired) return;
            _wired = true;
            houseRed ??= VendorLoader.Model("building_home_A_red");
            houseGreen ??= VendorLoader.Model("building_home_A_green");
            houseBlue ??= VendorLoader.Model("building_home_A_blue");
            houseYellow ??= VendorLoader.Model("building_home_A_yellow");
            townHallPrefab ??= VendorLoader.Model("building_castle_red") ?? VendorLoader.Model("building_church_red");
            libraryPrefab ??= VendorLoader.Model("building_church_blue") ?? VendorLoader.Model("building_church_green");
            cafePrefab ??= VendorLoader.Model("building_tavern_red") ?? VendorLoader.Model("building_tavern_yellow");
            workshopPrefab ??= VendorLoader.Model("building_blacksmith_yellow") ?? VendorLoader.Model("building_blacksmith_red");
            wellPrefab ??= VendorLoader.Model("building_well_blue") ?? VendorLoader.Model("building_well_green");
            cubeTreePrefab ??= VendorLoader.Model("tree_blocks") ?? VendorLoader.Model("tree_blocks.fbx");
            roundedTreePrefab ??= VendorLoader.Model("tree_pineRoundA") ?? VendorLoader.Model("tree_oak") ?? VendorLoader.Model("tree_fat");
            treePrefab ??= VendorLoader.Model("tree_single_A") ?? roundedTreePrefab;
            lampPrefab ??= VendorLoader.Model("tree-small"); // unused fallback
            barrelPrefab ??= VendorLoader.Model("barrel");
            bannerPrefab ??= VendorLoader.Model("flag-banner-long") ?? VendorLoader.Model("flag_red");
            gatePrefab ??= VendorLoader.Model("gate") ?? VendorLoader.Model("wall-narrow-gate") ?? VendorLoader.Model("tower-square-arch");
        }

        void BuildGround(TownMap map)
        {
            var ground = new GameObject("Ground").transform;
            ground.SetParent(_root, false);

            _grassMat = VillageLook.Lit(VillageLook.GrassA, 0.08f);
            var cobble = VillageLook.Lit(VillageLook.Cream, 0.12f);
            cobble.mainTexture = VillageLook.CreamCobble(64);
            cobble.SetTexture("_BaseMap", cobble.mainTexture);
            cobble.mainTextureScale = new Vector2(18f, 18f);
            _cobbleMat = cobble;

            var gw = map.width * TownCoords.TileSize;
            var gh = map.height * TownCoords.TileSize;
            VillageLook.QuadGround("Grass", gw, gh, _grassMat, ground,
                new Vector3(gw * 0.5f, -0.02f, gh * 0.5f));

            for (var y = 0; y < map.height; y++)
            {
                for (var x = 0; x < map.width; x++)
                {
                    var t = TownCoords.TerrainAt(map, x, y);
                    if (t == "grass") continue;
                    var pos = TownCoords.TileWorld(x, y);
                    if (t == "water")
                    {
                        StylizedKit.Fountain(ground, pos);
                        if (cubeTreePrefab != null)
                        {
                            VendorLoader.Instantiate(cubeTreePrefab, pos + Vector3.up * 1.4f, Quaternion.identity, ground, 1.1f, "FountainTree");
                        }
                        continue;
                    }

                    var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    slab.name = $"Pave_{x}_{y}";
                    slab.transform.SetParent(ground, false);
                    slab.transform.position = pos + Vector3.up * 0.03f;
                    slab.transform.localScale = new Vector3(TownCoords.TileSize * 1.02f, 0.07f, TownCoords.TileSize * 1.02f);
                    slab.GetComponent<Renderer>().sharedMaterial = _cobbleMat;
                    Object.Destroy(slab.GetComponent<Collider>());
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
                    var prefab = h > 0.66f ? roundedTreePrefab : treePrefab;
                    if (prefab != null)
                        VendorLoader.Instantiate(prefab, pos, rot, _root, treeScale * (0.85f + h * 0.4f), $"Tree_{n++}");
                    else
                        StylizedKit.CubeTree(_root, pos, 1.1f + h * 0.5f);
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
            _lamps.Add(lampA.GetComponent<Light>());
            _lamps.Add(lampB.GetComponent<Light>());

            StylizedKit.BannerPole(_root, plaza + new Vector3(6.4f, 0f, 5.5f));
            StylizedKit.Cart(_root, plaza + new Vector3(7.4f, 0f, 1.2f), Quaternion.Euler(0f, -25f, 0f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(-6.8f, 0f, 2.4f));
            StylizedKit.FlowerPatch(_root, plaza + new Vector3(4.8f, 0f, -5.2f));

            if (barrelPrefab != null)
            {
                VendorLoader.Instantiate(barrelPrefab, plaza + new Vector3(7.2f, 0f, 0.4f), Quaternion.identity, _root, 1.4f, "Barrel");
            }

            var gatePos = TownCoords.TileWorld(9, 15);
            if (gatePrefab != null)
                VendorLoader.Instantiate(gatePrefab, gatePos, Quaternion.identity, _root, 2.2f, "SouthGate");
            else
                StylizedKit.GateArch(_root, gatePos, Quaternion.identity);

            // Clouds — KayKit if present, otherwise skip (skybox carries the sky).
            var cloud = VendorLoader.Model("cloud_big") ?? VendorLoader.Model("cloud_small");
            if (cloud != null)
            {
                VendorLoader.Instantiate(cloud, new Vector3(20f, 28f, 55f), Quaternion.identity, _root, 4f, "CloudA");
                VendorLoader.Instantiate(cloud, new Vector3(60f, 32f, 18f), Quaternion.Euler(0f, 40f, 0f), _root, 3.2f, "CloudB");
            }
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
                Transform root;
                var vendor = PrefabFor(place);
                if (vendor != null && place.kind != "house")
                {
                    var go = VendorLoader.Instantiate(vendor, pos, rot, _root, vendorBuildingScale, place.id);
                    root = go.transform;
                    TintRoofs(go, RoofFor(place));
                }
                else
                {
                    root = BuildStylized(place, pos, rot).transform;
                }
                _places[place.id] = root;
            }
        }

        GameObject BuildStylized(Place place, Vector3 pos, Quaternion rot)
        {
            return place.kind switch
            {
                "town_hall" => StylizedKit.TownHall(_root, pos, rot),
                "library" => StylizedKit.Library(_root, pos, rot),
                "cafe" => StylizedKit.Cafe(_root, pos, rot),
                "workshop" => StylizedKit.Workshop(_root, pos, rot),
                _ => StylizedKit.House(_root, pos, rot, WallFor(place), RoofFor(place), place.id),
            };
        }

        GameObject PrefabFor(Place place)
        {
            return place.kind switch
            {
                "town_hall" => townHallPrefab,
                "library" => libraryPrefab,
                "cafe" => cafePrefab,
                "workshop" => workshopPrefab,
                _ => HouseVariant(place.id),
            };
        }

        GameObject HouseVariant(string id)
        {
            var h = StylizedKit.Hash(id.Length * 17.3f);
            if (h > 0.75f) return houseGreen;
            if (h > 0.5f) return houseBlue;
            if (h > 0.25f) return houseYellow;
            return houseRed;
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

        static void TintRoofs(GameObject go, Color roof)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var n = r.name.ToLowerInvariant();
                if (n.Contains("roof") || n.Contains("tile"))
                    VillageLook.Recolor(r.gameObject, roof, 0.7f);
            }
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
