using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Resolves shaders from serialized Resources first, then Shader.Find.
    /// Never constructs <c>new Material(null)</c>.
    /// </summary>
    public static class ShaderLib
    {
        public static Shader Lit => Pick(Cat()?.urpLit, "Shaders/URPLit",
            "Universal Render Pipeline/Lit", "Standard");

        public static Shader Unlit => Pick(Cat()?.urpUnlit, "Shaders/URPUnlit",
            "Universal Render Pipeline/Unlit", "Unlit/Color", "Unlit/Texture");

        public static Shader BuildingTwoTone => Pick(Cat()?.buildingTwoTone, "Shaders/BuildingTwoTone",
            "Neuralis/BuildingTwoTone");

        public static Shader Water => Pick(Cat()?.waterLit, "Shaders/WaterLit",
            "Neuralis/WaterLit", "Universal Render Pipeline/Lit");

        public static Shader Sky => Pick(Cat()?.skyGradient, "Shaders/SkyGradient",
            "Neuralis/SkyGradient", "Skybox/Procedural");

        public static Shader CloudPuff => Pick(Cat()?.cloudPuff, "Shaders/CloudPuff",
            "Neuralis/CloudPuff");

        public static Shader UnlitColor => Pick(Cat()?.unlitColor, "Shaders/UnlitColor",
            "Unlit/Color", "Universal Render Pipeline/Unlit");

        public static Shader UnlitTexture => Pick(Cat()?.unlitTexture, "Shaders/UnlitTexture",
            "Unlit/Texture", "Universal Render Pipeline/Unlit");

        public static Shader SkyboxProcedural => Pick(Cat()?.skyboxProcedural, "Shaders/SkyboxProcedural",
            "Skybox/Procedural");

        public static Shader TmpDistanceField => Pick(Cat()?.tmpDistanceField, "Shaders/TmpDistanceField",
            "TextMeshPro/Distance Field", "TextMeshPro/Mobile/Distance Field");

        public static Shader Error =>
            Shader.Find("Hidden/InternalErrorShader")
            ?? Shader.Find("Sprites/Default")
            ?? Shader.Find("UI/Default");

        static ShaderCatalog Cat() => ShaderCatalog.Loaded;

        static Shader Pick(Shader serialized, string resource, params string[] names)
        {
            if (serialized != null) return serialized;
            var mat = Resources.Load<Material>(resource);
            if (mat != null && mat.shader != null) return mat.shader;
            foreach (var n in names)
            {
                if (string.IsNullOrEmpty(n)) continue;
                var found = Shader.Find(n);
                if (found != null) return found;
            }
            Debug.LogError("Neuralis: shader missing from build (" + resource + "): " + string.Join(" | ", names));
            return Error;
        }

        public static Material Create(Shader shader, Color color)
        {
            if (shader == null)
            {
                Debug.LogError("Neuralis: shader lookup returned null; using error shader");
                shader = Error;
            }
            if (shader == null)
            {
                Debug.LogError("Neuralis: no fallback shader available");
                return null;
            }
            var m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }
    }
}
