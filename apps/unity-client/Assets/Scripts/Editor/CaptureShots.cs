#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Neuralis.Editor
{
    /// <summary>
    /// After Play Mode is running against the live server:
    /// Unity -executeMethod Neuralis.Editor.CaptureShots.Grab
    /// Writes PNGs next to the project (or /opt/cursor/artifacts when present).
    /// </summary>
    public static class CaptureShots
    {
        public static void Grab()
        {
            var dir = Directory.Exists("/opt/cursor/artifacts")
                ? "/opt/cursor/artifacts"
                : Path.Combine(Application.dataPath, "..", "Shots");
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("CaptureShots: no Camera.main");
                return;
            }

            var rt = new RenderTexture(1440, 900, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1440, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, "neuralis-unity-capture.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Debug.Log($"Wrote {dir}/neuralis-unity-capture.png");
        }
    }
}
#endif
