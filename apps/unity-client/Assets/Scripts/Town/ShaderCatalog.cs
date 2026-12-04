using UnityEngine;

namespace Neuralis
{
    /// <summary>
    /// Serialized shader references so WebGL stripping cannot drop shaders that
    /// runtime code loads by name. Lives at Resources/ShaderCatalog.
    /// </summary>
    [CreateAssetMenu(menuName = "Neuralis/Shader Catalog", fileName = "ShaderCatalog")]
    public class ShaderCatalog : ScriptableObject
    {
        public Shader urpLit;
        public Shader urpUnlit;
        public Shader buildingTwoTone;
        public Shader waterLit;
        public Shader skyGradient;
        public Shader cloudPuff;
        public Shader unlitColor;
        public Shader unlitTexture;
        public Shader skyboxProcedural;
        public Shader tmpDistanceField;
        public Shader tmpMobileDistanceField;

        static ShaderCatalog _loaded;

        public static ShaderCatalog Loaded
        {
            get
            {
                if (_loaded == null) _loaded = Resources.Load<ShaderCatalog>("ShaderCatalog");
                return _loaded;
            }
        }
    }
}
