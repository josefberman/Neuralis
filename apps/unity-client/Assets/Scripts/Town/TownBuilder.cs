using System.Collections.Generic;
using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Instantiates KayKit / Quaternius / Kenney prefabs onto the 19×19 Neuralis map.
    /// Assign prefabs in the inspector after the first Unity import. Missing slots
    /// fall back to tinted placeholders so layout can be verified without meshes.
    /// </summary>
    public class TownBuilder : MonoBehaviour
    {
        [Header("KayKit Medieval Hexagon (complete buildings)")]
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
        public GameObject lampPrefab;
        public GameObject barrelPrefab;
        public GameObject benchPrefab;
        public GameObject bannerPrefab;
        public GameObject gatePrefab;
        public GameObject roadStraight;
        public GameObject roadCorner;

        [Header("Scale")]
        [Tooltip("KayKit hex buildings sit on ~1-unit tiles; Neuralis tiles are 4 world units.")]
        public float buildingScale = 3.2f;
        public float treeScale = 2.4f;

        Transform _root;
        Transform _ground;
        bool _staticBuilt;
        readonly Dictionary<string, Transform> _places = new();

        public void EnsureWorld(WorldSnapshot world)
        {
            if (world?.map == null) return;
            if (_root == null)
            {
                var go = new GameObject("Town");
                _root = go.transform;
            }

            if (!_staticBuilt)
            {
                BuildGround(world.map);
                ScatterNature(world.map);
                _staticBuilt = true;
            }

            SyncPlaces(world.places);
        }

        public Transform PlaceRoot(string id)
        {
            _places.TryGetValue(id, out var t);
            return t;
        }

        void BuildGround(TownMap map)
        {
            _ground = new GameObject("Ground").transform;
            _ground.SetParent(_root, false);

            var grass = MakePlane("Grass", map.width * TownCoords.TileSize, map.height * TownCoords.TileSize,
                new Color(0.42f, 0.62f, 0.28f));
            grass.transform.SetParent(_ground, false);
            grass.transform.position = new Vector3(map.width * TownCoords.TileSize * 0.5f, -0.02f, map.height * TownCoords.TileSize * 0.5f);

            for (var y = 0; y < map.height; y++)
            {
                for (var x = 0; x < map.width; x++)
                {
                    var t = TownCoords.TerrainAt(map, x, y);
                    if (t == "grass") continue;
                    var pos = TownCoords.TileWorld(x, y);
                    if (t == "water")
                    {
                        SpawnOrPlaceholder(wellPrefab, pos, Quaternion.identity, buildingScale * 0.85f, new Color(0.96f, 0.96f, 0.98f), "Fountain");
                        var water = MakePlane($"Water_{x}_{y}", TownCoords.TileSize * 1.6f, TownCoords.TileSize * 1.6f,
                            new Color(0.55f, 0.85f, 0.86f, 0.85f), true);
                        water.transform.SetParent(_ground, false);
                        water.transform.position = pos + Vector3.up * 0.22f;
                        continue;
                    }

                    var cobble = t == "plaza"
                        ? new Color(0.97f, 0.94f, 0.88f)
                        : new Color(0.94f, 0.90f, 0.82f);
                    var prefab = roadStraight;
                    var slab = SpawnOrPlaceholder(prefab, pos + Vector3.up * 0.04f, Quaternion.identity, 1f, cobble, $"Pave_{x}_{y}");
                    slab.localScale = Vector3.one * TownCoords.TileSize * 0.98f;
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
                    var h = Hash(x * 13.7f + y * 8.1f);
                    if (h < 0.35f) continue;
                    var pos = TownCoords.TileWorld(x, y);
                    pos.x += (Hash(x + 3.1f) - 0.5f) * 1.2f;
                    pos.z += (Hash(y + 7.7f) - 0.5f) * 1.2f;
                    SpawnOrPlaceholder(treePrefab, pos, Quaternion.Euler(0f, h * 360f, 0f), treeScale, new Color(0.34f, 0.62f, 0.32f), $"Tree_{n++}");
                }
            }
        }

        void SyncPlaces(Place[] places)
        {
            if (places == null) return;
            foreach (var place in places)
            {
                if (place == null || _places.ContainsKey(place.id)) continue;
                var prefab = PrefabFor(place);
                var rot = FaceRoad(place.tile);
                var root = SpawnOrPlaceholder(prefab, TownCoords.TileWorld(place.tile), rot, buildingScale,
                    TownCoords.ParseHex(place.accentColor, new Color(0.91f, 0.77f, 0.60f)), place.id);
                _places[place.id] = root;
            }
        }

        GameObject PrefabFor(Place place)
        {
            return place.kind switch
            {
                "town_hall" => townHallPrefab,
                "library" => libraryPrefab,
                "cafe" => cafePrefab,
                "workshop" => workshopPrefab,
                "park" => wellPrefab,
                _ => HouseVariant(place.id),
            };
        }

        GameObject HouseVariant(string id)
        {
            var h = Hash(id.Length * 17.3f);
            if (h > 0.75f) return houseGreen != null ? houseGreen : houseRed;
            if (h > 0.5f) return houseBlue != null ? houseBlue : houseRed;
            if (h > 0.25f) return houseYellow != null ? houseYellow : houseRed;
            return houseRed;
        }

        static Quaternion FaceRoad(Vec2 tile)
        {
            // Prefer the +Z (south in Three.js) facade toward the nearest road axis.
            var tx = Mathf.RoundToInt(tile.x);
            var ty = Mathf.RoundToInt(tile.y);
            if (IsRoadAxis(ty + 1)) return Quaternion.identity;
            if (IsRoadAxis(ty - 1)) return Quaternion.Euler(0f, 180f, 0f);
            if (IsRoadAxis(tx + 1)) return Quaternion.Euler(0f, -90f, 0f);
            if (IsRoadAxis(tx - 1)) return Quaternion.Euler(0f, 90f, 0f);
            return Quaternion.identity;
        }

        static bool IsRoadAxis(int v) => v is 3 or 7 or 11 or 15;

        Transform SpawnOrPlaceholder(GameObject prefab, Vector3 pos, Quaternion rot, float scale, Color color, string name)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, pos, rot, _root);
                go.name = name;
                go.transform.localScale = Vector3.one * scale;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name + "_placeholder";
                go.transform.SetParent(_root, false);
                go.transform.SetPositionAndRotation(pos + Vector3.up * 1.1f, rot);
                go.transform.localScale = new Vector3(2.6f, 2.2f, 2.6f) * (scale / 3.2f);
                var r = go.GetComponent<Renderer>();
                r.material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"))
                {
                    color = color
                };
            }

            return go.transform;
        }

        static GameObject MakePlane(string name, float w, float d, Color color, bool transparent = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(w, d, 1f);
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            go.GetComponent<Renderer>().material = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static float Hash(float n)
        {
            var s = Mathf.Sin(n * 12.9898f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }
}
