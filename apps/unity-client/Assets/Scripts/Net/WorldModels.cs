using System;
using UnityEngine;

namespace Neuralis
{
    [Serializable]
    public class ViewerMessage
    {
        public string type;
        public WorldSnapshot world;
        public ChatMessageDto message;
        public string conversationId;
        public string botId;
        public bool active;
        public string status;
        public PublicBot bot;
        public long syncedAt;
    }

    [Serializable]
    public class WorldSnapshot
    {
        public int tick;
        public float timeOfDay;
        public int day;
        public string date;
        public float sunrise;
        public float sunset;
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
        public string title;
        public string model;
        public string presence;
        public bool thinking;
        public string thinkingStatus;
        public Vec2[] path;
        public MemoryLine[] memory;
    }

    [Serializable]
    public class PublicBot
    {
        public string id;
        public string externalId;
        public string name;
        public string title;
        public string color;
        public string model;
        public string homePlaceId;
        public string presence;
        public bool thinking;
        public string thinkingStatus;
        public bool hasBrain;
    }

    [Serializable]
    public class ChatMessageDto
    {
        public string id;
        public string conversationId;
        public string senderId;
        public string senderKind;
        public string senderName;
        public string text;
        public string[] images;
        public long createdAt;
        public string source;
        public string originId;
        public string externalId;
    }

    [Serializable]
    public class MemoryLine
    {
        public float t;
        public string text;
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
            WorldSnapshot world = null;
            try
            {
                var msg = JsonUtility.FromJson<ViewerMessage>(json);
                if (msg != null && msg.world != null && msg.world.map != null)
                    world = msg.world;
            }
            catch
            {
                /* try as bare snapshot */
            }

            if (world == null)
            {
                try
                {
                    world = JsonUtility.FromJson<WorldSnapshot>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"SnapshotJson: {e.Message}");
                }
            }

            if ((world == null || world.map == null) && json.TrimStart().StartsWith("{") && json.IndexOf("\"tick\"") >= 0)
            {
                try
                {
                    var wrapped = JsonUtility.FromJson<ViewerMessage>("{\"type\":\"snapshot\",\"world\":" + json + "}");
                    if (wrapped != null && wrapped.world != null) world = wrapped.world;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"SnapshotJson wrap: {e.Message}");
                }
            }

            if (world == null || world.map == null)
                Debug.LogWarning("SnapshotJson: map missing. jsonLen=" + json.Length + " head=" + json.Substring(0, Math.Min(180, json.Length)));
            if (world != null) Normalize(world);
            return world != null && world.map != null ? world : null;
        }

        public static void Normalize(WorldSnapshot world)
        {
            if (world == null) return;
            world.residents ??= System.Array.Empty<Resident>();
            world.places ??= System.Array.Empty<Place>();
            world.chats ??= System.Array.Empty<ChatLine>();
            if (world.map != null) world.map.tiles ??= System.Array.Empty<string>();
            foreach (var r in world.residents)
            {
                if (r == null) continue;
                r.path ??= System.Array.Empty<Vec2>();
                r.memory ??= System.Array.Empty<MemoryLine>();
            }
            foreach (var p in world.places)
            {
                if (p == null) continue;
                p.occupantIds ??= System.Array.Empty<string>();
            }
        }

        public static string Sanitize(string json)
        {
            return json ?? "";
        }
    }
}
