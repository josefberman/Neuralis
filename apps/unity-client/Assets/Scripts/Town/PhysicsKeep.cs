using UnityEngine;
using UnityEngine.Scripting;

namespace Neuralis
{
    /// <summary>
    /// KayKit FBX prefabs carry SphereColliders. IL2CPP stripEngineCode drops the
    /// type when gameplay C# never names it, then Instantiate logs
    /// "Can't add component because class 'SphereCollider' doesn't exist".
    /// </summary>
    [Preserve]
    static class PhysicsKeep
    {
        [Preserve]
        static void Keep()
        {
            _ = typeof(SphereCollider);
            _ = typeof(BoxCollider);
            _ = typeof(CapsuleCollider);
            _ = typeof(MeshCollider);
            _ = typeof(Rigidbody);
            _ = typeof(CharacterController);
        }
    }
}
