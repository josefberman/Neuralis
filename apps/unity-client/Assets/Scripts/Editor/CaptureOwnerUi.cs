#if UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Neuralis.Editor
{
    /// <summary>
    /// Captures the village owner UI: roster, markdown chat, typing, roster-sync before/after.
    /// Unity -executeMethod Neuralis.Editor.CaptureOwnerUi.Run
    /// </summary>
    public static class CaptureOwnerUi
    {
        const int Width = 1600;
        const int Height = 1000;

        public static void Run()
        {
            ProjectSetup.Configure();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Village.unity");
            var app = UnityEngine.Object.FindFirstObjectByType<AppBootstrap>();
            if (app == null)
            {
                var go = new GameObject("Neuralis");
                app = go.AddComponent<AppBootstrap>();
            }

            var httpBase = (Environment.GetEnvironmentVariable("NEURALIS_HTTP") ?? "http://127.0.0.1:8787").TrimEnd('/');
            var json = Fetch(httpBase + "/api/v1/world");
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("CaptureOwnerUi: no snapshot from " + httpBase);
                return;
            }

            var world = SnapshotJson.ParseWorld(json) ?? SnapshotJson.ParseWorld("{\"type\":\"snapshot\",\"world\":" + json + "}");
            if (world == null || world.map == null)
            {
                Debug.LogError("CaptureOwnerUi: failed to parse snapshot");
                return;
            }

            world = Stage(world);
            app.EnsureInit();
            app.ApplyOffline(world);
            app.Hud?.SetStatus("Live");
            HideWorldLabels();

            var ui = app.VillageUi;
            if (ui == null)
            {
                ui = app.gameObject.AddComponent<VillageUi>();
            }
            var cam = app.Iso != null ? app.Iso.CameraComponent : Camera.main;
            ui.Bind(UnityEngine.Object.FindFirstObjectByType<ResidentView>(), app.Iso);
            ui.Build(cam);
            ui.SetWorldCamera(cam);
            ui.Api = OwnerApi.FromPrefs();
            var token = Environment.GetEnvironmentVariable("NEURALIS_OWNER_TOKEN");
            if (!string.IsNullOrEmpty(token)) ui.Api.OwnerToken = token;
            var http = Environment.GetEnvironmentVariable("NEURALIS_HTTP");
            if (!string.IsNullOrEmpty(http)) ui.Api.BaseUrl = http.TrimEnd('/');

            var listed = LoadBots(ui.Api);
            var bots = listed.bots ?? Array.Empty<PublicBot>();
            if (bots.Length == 0)
            {
                bots = new[]
                {
                    DemoBot("willow", "Willow", "plaza poet", "#c4456a", "Rogue"),
                    DemoBot("nico", "Nico", "night watch", "#4db8a6", "Barbarian"),
                };
            }
            foreach (var b in bots)
            {
                if (b == null) continue;
                b.thinking = false;
                b.thinkingStatus = "";
                b.presence = "online";
            }
            var now = listed.syncedAt > 0 ? listed.syncedAt : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            ui.ApplyBots(bots, now);
            ui.ShowRoster(true);
            ui.HideModals();
            app.Hud?.SetStatus("Live");

            var iso = app.Iso;
            iso.SetView(new Vector3(38f, 1.05f, 49f), -90f * Mathf.Deg2Rad, 23.5f, 15.5f);
            app.Clock.Apply(10 * 60f);
            app.Town.SetNightWindows(false);

            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Shots"));
            Directory.CreateDirectory(dir);

            TryWrite(iso, Path.Combine(dir, "ui-sync-before.png"));
            TryWrite(iso, Path.Combine(dir, "ui-roster.png"));

            var focus = Array.Find(bots, b => b != null && b.name == "Willow") ?? bots[0];
            ui.OpenChat(focus, false);
            var history = DemoMarkdown(focus.name);
            ui.InjectHistory(history);
            iso.SetView(new Vector3(36.2f, 0.9f, 46.5f), -90f * Mathf.Deg2Rad, 26.5f, 15.5f);
            if (world.residents != null && world.residents.Length > 0 && app.Residents != null)
                app.Residents.ShowSpeech(world.residents[0].id, "The water is glassy this hour.");
            TryWrite(iso, Path.Combine(dir, "ui-chat.png"));

            ui.InjectHistory(history, "Reading Josef's note…");
            TryWrite(iso, Path.Combine(dir, "ui-typing.png"));

            ui.CloseChat();
            HideWorldLabels();
            iso.SetView(new Vector3(38f, 1.05f, 49f), -90f * Mathf.Deg2Rad, 23.5f, 15.5f);
            var after = new[]
            {
                bots.Length > 1 ? bots[1] : DemoBot("nico", "Nico", "night watch", "#4db8a6", "Barbarian"),
                DemoBot("ada", "Ada", "gate scribe", "#6d28d9", "Rogue"),
            };
            ui.OnBotRemoved(focus.id);
            ui.ApplyBots(after, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            TryWrite(iso, Path.Combine(dir, "ui-sync-after.png"));

            Debug.Log("CaptureOwnerUi wrote " + dir);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static BotsResponse LoadBots(OwnerApi api)
        {
            try
            {
                var raw = Fetch(api.BaseUrl + "/api/v1/owner/bots", api.OwnerToken);
                if (string.IsNullOrEmpty(raw)) return new BotsResponse { bots = Array.Empty<PublicBot>() };
                var wrap = OwnerJson.Bots(raw);
                wrap.bots ??= Array.Empty<PublicBot>();
                return wrap;
            }
            catch (Exception e)
            {
                Debug.LogWarning("CaptureOwnerUi bots: " + e.Message);
                return new BotsResponse { bots = Array.Empty<PublicBot>() };
            }
        }

        static ChatMessageDto[] LoadMessages(OwnerApi api, string botId)
        {
            try
            {
                var raw = Fetch(api.BaseUrl + "/api/v1/owner/bots/" + botId + "/messages?limit=80", api.OwnerToken);
                if (string.IsNullOrEmpty(raw)) return Array.Empty<ChatMessageDto>();
                return OwnerJson.Messages(raw).messages ?? Array.Empty<ChatMessageDto>();
            }
            catch
            {
                return Array.Empty<ChatMessageDto>();
            }
        }

        static PublicBot DemoBot(string id, string name, string title, string color, string model)
        {
            return new PublicBot
            {
                id = id,
                externalId = id,
                name = name,
                title = title,
                color = color,
                model = model,
                presence = "online",
                thinking = false,
                thinkingStatus = "",
                hasBrain = true,
            };
        }

        static ChatMessageDto[] DemoMarkdown(string botName)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return new[]
            {
                new ChatMessageDto
                {
                    id = "m1",
                    senderKind = "owner",
                    senderName = "Josef",
                    text = "How is the fountain this morning?",
                    createdAt = now - 120000,
                },
                new ChatMessageDto
                {
                    id = "m2",
                    senderKind = "bot",
                    senderName = botName,
                    text = "Clear and cold. I'll stay on the plaza until noon — shout if you want a walk to the gate.",
                    createdAt = now - 90000,
                },
                new ChatMessageDto
                {
                    id = "m3",
                    senderKind = "owner",
                    senderName = "Josef",
                    text = "Bring Nico if the gate is quiet.",
                    createdAt = now - 30000,
                },
                new ChatMessageDto
                {
                    id = "m4",
                    senderKind = "bot",
                    senderName = botName,
                    text = "Will do. **Nico** is on the night watch. We'll lock the side door and wave from the step.",
                    createdAt = now - 5000,
                },
            };
        }

        static WorldSnapshot Stage(WorldSnapshot world)
        {
            world.timeOfDay = 10 * 60;
            if (world.residents == null) return world;
            var spots = new[]
            {
                new Vec2 { x = 9.05f, y = 12.35f },
                new Vec2 { x = 10.35f, y = 10.7f },
                new Vec2 { x = 8.55f, y = 10.55f },
                new Vec2 { x = 10.55f, y = 10.4f },
                new Vec2 { x = 8.9f, y = 11.15f },
            };
            var headings = new[] { 3.12f, 2.95f, 3.35f, 2.75f, 3.05f };
            var i = 0;
            foreach (var r in world.residents)
            {
                if (r == null) continue;
                r.insidePlaceId = "";
                r.activity = i == 0 || i == 4 ? "walking" : "relaxing";
                r.position = spots[i % spots.Length];
                r.heading = headings[i % headings.Length];
                i++;
            }
            return world;
        }

        static void HideWorldLabels()
        {
            foreach (var tm in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                tm.gameObject.SetActive(false);
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.gameObject.name == "Speech") canvas.gameObject.SetActive(false);
            }
        }

        static string Fetch(string url, string token = null)
        {
            try
            {
                using var client = new WebClient();
                client.Headers.Add("Accept", "application/json");
                if (!string.IsNullOrEmpty(token))
                    client.Headers.Add("Authorization", "Bearer " + token);
                return client.DownloadString(url);
            }
            catch (Exception e)
            {
                Debug.LogWarning("CaptureOwnerUi fetch: " + e.Message);
                return null;
            }
        }

        static void TryWrite(IsoRtsCamera iso, string path)
        {
            try { Write(iso, path); }
            catch (Exception e) { Debug.LogError("CaptureOwnerUi write " + path + ": " + e); }
        }

        static void Write(IsoRtsCamera iso, string path)
        {
            iso.EnsureCamera();
            var cam = iso.CameraComponent != null ? iso.CameraComponent : Camera.main;
            if (cam == null)
            {
                Debug.LogError("CaptureOwnerUi: no camera");
                return;
            }

            foreach (var view in UnityEngine.Object.FindObjectsByType<ResidentView>(FindObjectsSortMode.None))
                view.SampleNow(0.4f);
            foreach (var anim in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                anim.enabled = true;
                anim.Update(0.4f);
            }

            cam.enabled = true;
            cam.tag = "MainCamera";
            cam.allowHDR = true;
            cam.allowMSAA = false;
            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.renderShadows = true;
            urpCam.renderType = CameraRenderType.Base;

            Canvas.ForceUpdateCanvases();
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
                    canvas.worldCamera = cam;
            }

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log("Wrote " + path);
            if (Directory.Exists("/opt/cursor/artifacts"))
                File.Copy(path, Path.Combine("/opt/cursor/artifacts", Path.GetFileName(path)), true);
        }
    }
}
#endif
