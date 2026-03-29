using UnityEngine;

public static class PhysicsTypePreserver
{
    // Keep physics collider types referenced so string-based AddComponent calls
    // in third-party assets still work on IL2CPP builds.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PreservePhysicsTypes()
    {
        _ = typeof(BoxCollider);
        _ = typeof(CapsuleCollider);
        _ = typeof(SphereCollider);
        _ = typeof(MeshCollider);
    }
}
