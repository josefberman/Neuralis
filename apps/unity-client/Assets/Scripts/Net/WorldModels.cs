using System;
using UnityEngine;

namespace Neuralis
{
    [Serializable]
    public class ViewerMessage
    {
        public string type;
        public WorldSnapshot world;
    }

    [Serializable]
    public class WorldSnapshot
    {
        public int tick;
        public float timeOfDay;
        public int day;
        public Resident[] residents;
        public Place[] places;
        public TownMap map;
        public ChatLine[] chats;
    }

    [Serializable]
    public class Resident
    {
        public string id;
        public string name;
        public string color;
        public string homePlaceId;
        public Vec2 position;
        public float heading;
        public string activity;
        public string insidePlaceId;
        public string kind;
    }

    [Serializable]
    public class Place
    {
        public string id;
        public string name;
        public string kind;
        public Vec2 tile;
        public string[] occupantIds;
        public string ownerResidentId;
        public string description;
        public string accentColor;
    }

    [Serializable]
    public class ChatLine
    {
        public string id;
        public string residentId;
        public string name;
        public string text;
        public float t;
        public Vec2 tile;
    }

    [Serializable]
    public class TownMap
    {
        public int width;
        public int height;
        public string[] tiles;
    }

    [Serializable]
    public class Vec2
    {
        public float x;
        public float y;
    }

    public static class TownCoords
    {
        public const float TileSize = 4f;
        public const int MapWidth = 19;
        public const int MapHeight = 19;

        public static Vector3 ResidentWorld(Vec2 pos)
        {
            return new Vector3(pos.x * TileSize, 0f, pos.y * TileSize);
        }

        public static Vector3 TileWorld(Vec2 tile)
        {
            return new Vector3((tile.x + 0.5f) * TileSize, 0f, (tile.y + 0.5f) * TileSize);
        }

        public static Vector3 TileWorld(int x, int y)
        {
            return new Vector3((x + 0.5f) * TileSize, 0f, (y + 0.5f) * TileSize);
        }

        public static string TerrainAt(TownMap map, int x, int y)
        {
            if (map?.tiles == null || x < 0 || y < 0 || x >= map.width || y >= map.height)
                return null;
            var i = y * map.width + x;
            return i >= 0 && i < map.tiles.Length ? map.tiles[i] : null;
        }

        public static Color ParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            if (ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return fallback;
        }
    }

    public static class SnapshotJson
    {
        public static WorldSnapshot ParseWorld(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            json = Sanitize(json);
            try
            {
                var msg = JsonUtility.FromJson<ViewerMessage>(json);
                if (msg != null && msg.world != null) return msg.world;
            }
            catch
            {
                /* try as bare snapshot */
            }

            try
            {
                return JsonUtility.FromJson<WorldSnapshot>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SnapshotJson: {e.Message}");
                return null;
            }
        }

        public static string Sanitize(string json)
        {
            return json.Replace(":null", ":\"\"").Replace(": null", ":\"\"");
        }
    }
}
