#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Neuralis.Editor
{
    /// <summary>
    /// Headless URP project wiring: vendor copy, pipeline asset, SSAO, starter scene.
    /// Unity -executeMethod Neuralis.Editor.ProjectSetup.Configure
    /// </summary>
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Settings";
        const string ScenePath = "Assets/Scenes/Village.unity";
        const string VendorDest = "Assets/Vendor";

        public static void Configure()
        {
            try
            {
                CopyVendor();
                EnsureFolders();
                var renderer = EnsureRenderer();
                var urp = EnsureUrp(renderer);
                if (urp != null)
                {
                    GraphicsSettings.defaultRenderPipeline = urp;
                    QualitySettings.renderPipeline = urp;
                    var so = new SerializedObject(urp);
                    Set(so, "m_ShadowDistance", 120f);
                    Set(so, "m_ShadowCascadeCount", 4);
                    Set(so, "m_SoftShadowsSupported", true);
                    Set(so, "m_MainLightShadowmapResolution", 4096);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                QualitySettings.shadows = UnityEngine.ShadowQuality.All;
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
                QualitySettings.shadowDistance = 120f;
                QualitySettings.antiAliasing = 4;
                QualitySettings.pixelLightCount = 8;
                if (urp != null)
                {
                    var soLights = new SerializedObject(urp);
                    Set(soLights, "m_AdditionalLightsPerObjectLimit", 8);
                    Set(soLights, "m_AdditionalLightsRenderingMode", 1);
                    soLights.ApplyModifiedPropertiesWithoutUndo();
                }
                EnableBothInputBackends();
                AddSsao(renderer);
                FixVendorTextures();
                EnsureShaderResources();
                EnsureWebGlPlayer();
                EnsureTmp();
                EnsureScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("ProjectSetup.Configure complete");
            }
            catch (Exception e)
            {
                Debug.LogError("ProjectSetup failed: " + e);
            }
        }

        public static void CopyVendor()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var src = Path.Combine(projectRoot, "ThirdParty");
            var dest = Path.Combine(projectRoot, VendorDest);
            if (!Directory.Exists(src))
            {
                Debug.LogWarning("ThirdParty not found at " + src);
                return;
            }
            var sentinel = Path.Combine(dest, "KayKitMedievalHexagon");
            if (!Directory.Exists(dest) || !Directory.Exists(sentinel))
            {
                if (Directory.Exists(dest) && !Directory.Exists(sentinel))
                    FileUtil.DeleteFileOrDirectory(dest);
                FileUtil.CopyFileOrDirectory(src, dest);
                Debug.Log("Copied ThirdParty → Assets/Vendor");
            }
        }

        static void FixVendorTextures()
        {
            var folders = new[] { "Assets/Vendor" };
            if (!AssetDatabase.IsValidFolder(folders[0])) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", folders))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                var adventurer = path.IndexOf("KayKitAdventurers", StringComparison.OrdinalIgnoreCase) >= 0
                                 || path.IndexOf("adventurer", StringComparison.OrdinalIgnoreCase) >= 0;
                if (importer.sRGBTexture && importer.textureType == TextureImporterType.Default) continue;
                importer.sRGBTexture = true;
                importer.textureType = TextureImporterType.Default;
                if (adventurer) importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Shaders"))
                AssetDatabase.CreateFolder("Assets/Resources", "Shaders");
        }

        static void EnsureWebGlPlayer()
        {
            PlayerSettings.WebGL.template = "PROJECT:Neuralis";
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.defaultWebScreenWidth = 1920;
            PlayerSettings.defaultWebScreenHeight = 1080;
            QualitySettings.SetQualityLevel(1, true);
            QualitySettings.antiAliasing = 4;
            var qualityAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (qualityAssets != null && qualityAssets.Length > 0)
            {
                var qso = new SerializedObject(qualityAssets[0]);
                var map = qso.FindProperty("m_PerPlatformDefaultQuality");
                if (map != null)
                {
                    for (var i = 0; i < map.arraySize; i++)
                    {
                        var e = map.GetArrayElementAtIndex(i);
                        var first = e.FindPropertyRelative("first");
                        var second = e.FindPropertyRelative("second");
                        if (first != null && second != null && first.stringValue == "WebGL")
                            second.intValue = 1;
                    }
                    qso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            foreach (var path in new[] { SettingsDir + "/PC_RPAsset.asset", SettingsDir + "/Mobile_RPAsset.asset", SettingsDir + "/NeuralisURP.asset" })
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (urp == null) continue;
                var so = new SerializedObject(urp);
                Set(so, "m_RenderScale", 1f);
                Set(so, "m_MSAA", 4);
                Set(so, "m_MsaaSampleCount", 4);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(urp);
            }
        }

        static void EnsureTmp()
        {
            const string settingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (!File.Exists(settingsPath))
            {
                try
                {
                    TMP_PackageResourceImporter.ImportResources(true, false, false);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("TMP essentials: " + e.Message);
                }
                AssetDatabase.Refresh();
            }
            Directory.CreateDirectory("Assets/Resources/Fonts");
            var srcDir = "Assets/TextMesh Pro/Resources/Fonts & Materials";
            if (Directory.Exists(srcDir))
            {
                foreach (var f in Directory.GetFiles(srcDir))
                {
                    if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                    var dst = "Assets/Resources/Fonts/" + Path.GetFileName(f);
                    if (!File.Exists(dst))
                        AssetDatabase.CopyAsset(f.Replace('\\', '/'), dst);
                }
            }
        }

        static Material EnsureMat(string name, string shaderName, bool emission = false, bool normal = false)
        {
            var path = "Assets/Resources/Shaders/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader != null ? shader : Shader.Find("Hidden/InternalErrorShader"));
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            if (normal) mat.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsureShaderResources()
        {
            EnsureFolders();
            var lit = EnsureMat("URPLit", "Universal Render Pipeline/Lit", emission: true, normal: true);
            var unlit = EnsureMat("URPUnlit", "Universal Render Pipeline/Unlit");
            var twoTone = EnsureMat("BuildingTwoTone", "Neuralis/BuildingTwoTone");
            var water = EnsureMat("WaterLit", "Neuralis/WaterLit", normal: true);
            var sky = EnsureMat("SkyGradient", "Neuralis/SkyGradient");
            var cloud = EnsureMat("CloudPuff", "Neuralis/CloudPuff");
            var unlitColor = EnsureMat("UnlitColor", "Unlit/Color");
            var unlitTex = EnsureMat("UnlitTexture", "Unlit/Texture");
            var skyProc = EnsureMat("SkyboxProcedural", "Skybox/Procedural");
            var tmpDf = EnsureMat("TmpDistanceField", "TextMeshPro/Distance Field");
            var tmpMobile = EnsureMat("TmpMobileDistanceField", "TextMeshPro/Mobile/Distance Field");

            const string catPath = "Assets/Resources/ShaderCatalog.asset";
            var cat = AssetDatabase.LoadAssetAtPath<ShaderCatalog>(catPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<ShaderCatalog>();
                AssetDatabase.CreateAsset(cat, catPath);
            }
            cat.urpLit = lit != null ? lit.shader : Shader.Find("Universal Render Pipeline/Lit");
            cat.urpUnlit = unlit != null ? unlit.shader : Shader.Find("Universal Render Pipeline/Unlit");
            cat.buildingTwoTone = twoTone != null ? twoTone.shader : Shader.Find("Neuralis/BuildingTwoTone");
            cat.waterLit = water != null ? water.shader : Shader.Find("Neuralis/WaterLit");
            cat.skyGradient = sky != null ? sky.shader : Shader.Find("Neuralis/SkyGradient");
            cat.cloudPuff = cloud != null ? cloud.shader : Shader.Find("Neuralis/CloudPuff");
            cat.unlitColor = unlitColor != null ? unlitColor.shader : Shader.Find("Unlit/Color");
            cat.unlitTexture = unlitTex != null ? unlitTex.shader : Shader.Find("Unlit/Texture");
            cat.skyboxProcedural = skyProc != null ? skyProc.shader : Shader.Find("Skybox/Procedural");
            cat.tmpDistanceField = tmpDf != null ? tmpDf.shader : Shader.Find("TextMeshPro/Distance Field");
            cat.tmpMobileDistanceField = tmpMobile != null ? tmpMobile.shader : Shader.Find("TextMeshPro/Mobile/Distance Field");
            EditorUtility.SetDirty(cat);

            const string svcPath = "Assets/Resources/NeuralisShaders.shadervariants";
            var svc = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>(svcPath);
            if (svc == null)
            {
                svc = new ShaderVariantCollection();
                AssetDatabase.CreateAsset(svc, svcPath);
            }
            AddVariant(svc, cat.urpLit);
            AddVariant(svc, cat.urpUnlit);
            AddVariant(svc, cat.buildingTwoTone);
            AddVariant(svc, cat.waterLit);
            AddVariant(svc, cat.skyGradient);
            AddVariant(svc, cat.cloudPuff);
            AddVariant(svc, cat.unlitColor);
            AddVariant(svc, cat.unlitTexture);
            AddVariant(svc, cat.skyboxProcedural);
            AddVariant(svc, cat.tmpDistanceField);
            AddVariant(svc, cat.tmpMobileDistanceField);
            EditorUtility.SetDirty(svc);
        }

        static void AddVariant(ShaderVariantCollection svc, Shader shader)
        {
            if (shader == null || svc == null) return;
            foreach (var pass in new[] { PassType.Normal, PassType.ForwardBase, PassType.ScriptableRenderPipeline, PassType.ScriptableRenderPipelineDefaultUnlit })
            {
                try
                {
                    svc.Add(new ShaderVariantCollection.ShaderVariant(shader, pass));
                }
                catch
                {
                    // Variant/pass not valid for this shader on this pipeline.
                }
            }
        }

        static UniversalRendererData EnsureRenderer()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SettingsDir + "/PC_Renderer.asset")
                           ?? AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SettingsDir + "/NeuralisRenderer.asset");
            if (existing != null) return existing;
            const string path = SettingsDir + "/NeuralisRenderer.asset";
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            data.name = "NeuralisRenderer";
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        static UniversalRenderPipelineAsset EnsureUrp(UniversalRendererData renderer)
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SettingsDir + "/PC_RPAsset.asset")
                           ?? AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SettingsDir + "/NeuralisURP.asset");
            if (existing != null) return existing;
            const string path = SettingsDir + "/NeuralisURP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (urp != null) return urp;

            var create = typeof(UniversalRenderPipelineAsset).GetMethod("Create",
                BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(ScriptableRendererData[]) }, null);
            if (create != null)
            {
                urp = (UniversalRenderPipelineAsset)create.Invoke(null, new object[] { new ScriptableRendererData[] { renderer } });
            }
            else
            {
                urp = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                var so = new SerializedObject(urp);
                var list = so.FindProperty("m_RendererDataList");
                if (list != null)
                {
                    list.arraySize = 1;
                    list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            AssetDatabase.CreateAsset(urp, path);
            var so2 = new SerializedObject(urp);
            Set(so2, "m_SupportsHDR", true);
            Set(so2, "m_MsaaSampleCount", 4);
            Set(so2, "m_MainLightShadowsSupported", true);
            Set(so2, "m_MainLightShadowmapResolution", 2048);
            Set(so2, "m_SoftShadowsSupported", true);
            Set(so2, "m_ShadowDistance", 90f);
            Set(so2, "m_ShadowCascadeCount", 2);
            so2.ApplyModifiedPropertiesWithoutUndo();
            return urp;
        }

        static void Set(SerializedObject so, string name, object value)
        {
            var p = so.FindProperty(name);
            if (p == null) return;
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
            }
        }

        static void EnableBothInputBackends()
        {
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0) return;
                var so = new SerializedObject(assets[0]);
                var p = so.FindProperty("activeInputHandler");
                if (p != null)
                {
                    p.intValue = 2;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Input backend: " + e.Message);
            }
        }

        static void AddSsao(UniversalRendererData renderer)
        {
            var t = FindSsaoType();
            if (t == null)
            {
                Debug.LogWarning("SSAO renderer feature type not found");
                return;
            }
            var so = new SerializedObject(renderer);
            var features = so.FindProperty("m_RendererFeatures");
            if (features == null) return;
            for (var i = 0; i < features.arraySize; i++)
            {
                var f = features.GetArrayElementAtIndex(i).objectReferenceValue;
                if (f != null && t.IsInstanceOfType(f)) return;
            }
            var feature = ScriptableObject.CreateInstance(t);
            feature.name = "SSAO";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            var map = so.FindProperty("m_RendererFeaturesMap");
            if (map != null)
            {
                map.arraySize = features.arraySize;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        static Type FindSsaoType()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion")
                         ?? asm.GetType("UnityEngine.Rendering.Universal.RendererFeatures.ScreenSpaceAmbientOcclusion");
                if (t != null) return t;
                foreach (var type in asm.GetTypes())
                {
                    if (type.Name == "ScreenSpaceAmbientOcclusion") return type;
                }
            }
            return null;
        }

        static void EnsureScene()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Neuralis");
            go.AddComponent<AppBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
#endif
