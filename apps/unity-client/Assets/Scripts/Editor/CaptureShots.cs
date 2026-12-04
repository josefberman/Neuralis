#if UNITY_EDITOR
using System;
using System.IO;
using System.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Neuralis.Editor
{
    /// <summary>
    /// Builds the village from the live server snapshot (HTTP) and writes
    /// day overview, two close-ups, and night PNGs.
    /// Unity -executeMethod Neuralis.Editor.CaptureShots.Run
    /// </summary>
    public static class CaptureShots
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

            var json = FetchSnapshot(app.HttpSnapshotUrl);
            Debug.Log("CaptureShots fetch len=" + (json?.Length ?? 0) + " from " + app.HttpSnapshotUrl);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("CaptureShots: no snapshot from " + app.HttpSnapshotUrl);
                return;
            }

            var world = SnapshotJson.ParseWorld(json) ?? SnapshotJson.ParseWorld("{\"type\":\"snapshot\",\"world\":" + json + "}");
            if (world == null || world.map == null)
            {
                Debug.LogError("CaptureShots: failed to parse snapshot. head=" + json.Substring(0, Math.Min(240, json.Length)));
                return;
            }

            world = StageForShots(world);
            app.EnsureInit();
            app.ApplyOffline(world);
            HideHud();
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            Debug.Log($"CaptureShots: places={world.places?.Length ?? 0} residents={world.residents?.Length ?? 0} map={world.map?.width}x{world.map?.height} renderers={renderers.Length}");

            var iso = app.Iso;
            var plaza = new Vector3(38f, 0f, 38f);
            var dir = Path.Combine(ShotsDir());
            Directory.CreateDirectory(dir);

            app.Clock.Apply(10 * 60f);
            app.Town.SetNightWindows(false);
            iso.SetView(new Vector3(38f, 1.5f, 48f), -92f * Mathf.Deg2Rad, 28f, 16.5f);
            iso.EnsureCamera();
            var warm = iso.CameraComponent;
            if (warm != null)
            {
                SampleMotion();
                warm.Render();
                warm.Render();
            }
            Write(iso, Path.Combine(dir, "day-overview.png"));

            iso.SetView(new Vector3(38f, 1.05f, 49f), -90f * Mathf.Deg2Rad, 23.5f, 15.5f);
            Write(iso, Path.Combine(dir, "street-toward-gate.png"));

            iso.SetView(new Vector3(38f, 0.55f, 38.1f), -90f * Mathf.Deg2Rad, 15.5f, 26f);
            Write(iso, Path.Combine(dir, "closeup-fountain.png"));

            iso.SetView(new Vector3(30.8f, 1.2f, 44.5f), 0f, 8.2f, 12f);
            Write(iso, Path.Combine(dir, "closeup-houses.png"));

            app.Clock.Apply(21 * 60f + 20f);
            app.Town.SetNightWindows(true);
            iso.SetView(new Vector3(38f, 1.05f, 49f), -90f * Mathf.Deg2Rad, 23.5f, 15.5f);
            Write(iso, Path.Combine(dir, "night.png"));

            Debug.Log("CaptureShots wrote " + dir);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static void Grab() => Run();

        static void SampleMotion()
        {
            foreach (var view in UnityEngine.Object.FindObjectsByType<ResidentView>(FindObjectsSortMode.None))
                view.SampleNow(0.4f);
            foreach (var anim in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                anim.enabled = true;
                anim.Update(0.4f);
            }
            foreach (var player in UnityEngine.Object.FindObjectsByType<Animation>(FindObjectsSortMode.None))
            {
                if (player.clip == null) continue;
                player.Play();
                var state = player[player.clip.name];
                if (state != null) state.time = 0.28f;
                player.Sample();
            }
        }

        static void HideHud()
        {
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                canvas.enabled = false;
            foreach (var tm in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                tm.gameObject.SetActive(false);
        }

        static WorldSnapshot StageForShots(WorldSnapshot world)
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
            var headings = new[] { 0.08f, -0.4f, 1.15f, 2.4f, 0.35f };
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

        static string FetchSnapshot(string url)
        {
            try
            {
                using var client = new WebClient();
                client.Headers.Add("Accept", "application/json");
                return client.DownloadString(url);
            }
            catch (Exception e)
            {
                Debug.LogWarning("CaptureShots fetch: " + e.Message);
                return null;
            }
        }

        static void Write(IsoRtsCamera iso, string path)
        {
            iso.EnsureCamera();
            var cam = iso.CameraComponent != null ? iso.CameraComponent : Camera.main;
            if (cam == null)
            {
                Debug.LogError("CaptureShots: no camera");
                return;
            }

            SampleMotion();
            cam.enabled = true;
            cam.tag = "MainCamera";
            cam.allowHDR = true;
            cam.allowMSAA = false;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.renderShadows = true;
            urpCam.renderType = CameraRenderType.Base;
            Debug.Log($"CaptureShots camera pos={cam.transform.position} fwd={cam.transform.forward} path={path}");

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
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
            CopyToArtifacts(path);
        }

        static string ShotsDir()
        {
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Shots"));
            Directory.CreateDirectory(root);
            return root;
        }

        static void CopyToArtifacts(string path)
        {
            if (!Directory.Exists("/opt/cursor/artifacts")) return;
            File.Copy(path, Path.Combine("/opt/cursor/artifacts", Path.GetFileName(path)), true);
        }
    }
}
#endif
