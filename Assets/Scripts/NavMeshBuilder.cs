using UnityEngine;
using Unity.AI.Navigation;

public class NavMeshBuilder : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateNavMeshBeforeScene()
    {
        Debug.Log("[NavMeshBuilder] Pre-scene NavMesh creation");
    }

    private void Start()
    {
        // Create a large floor for NavMesh
        GameObject groundGO = GameObject.Find("GlobalGround");
        if (groundGO == null)
        {
            groundGO = new GameObject("GlobalGround");
            groundGO.transform.SetParent(null);
        }

        // Create or update collider
        BoxCollider collider = groundGO.GetComponent<BoxCollider>();
        if (collider == null)
        {
            collider = groundGO.AddComponent<BoxCollider>();
        }
        
        collider.size = new Vector3(100, 0.1f, 100);
        groundGO.transform.position = new Vector3(0, -0.5f, 0);

        // Create NavMeshSurface
        NavMeshSurface surface = groundGO.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = groundGO.AddComponent<NavMeshSurface>();
        }

        // Build NavMesh
        surface.BuildNavMesh();
        Debug.Log("[NavMeshBuilder] Global NavMesh created and built");
    }
}
