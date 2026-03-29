using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class SceneSetup : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SetupBeforeScene()
    {
        Debug.Log("[Setup] Pre-scene initialization");
    }

    private void Start()
    {
        Debug.Log("[Setup] Scene loaded, checking components");
        SetupScenarioNavMesh();
        EnsureAgentsHaveNavMeshComponent();
    }

    private void SetupScenarioNavMesh()
    {
        // Find the scenario floor
        Transform scenarioFloor = FindObjectByNameInScene("Ground");
        if (scenarioFloor == null)
        {
            Debug.LogWarning("[Setup] Ground not found, NavMesh cannot be set up");
            return;
        }

        // Ensure BoxCollider for raycast
        BoxCollider collider = scenarioFloor.GetComponent<BoxCollider>();
        if (collider == null)
        {
            collider = scenarioFloor.gameObject.AddComponent<BoxCollider>();
            Debug.Log("[Setup] Added BoxCollider to Ground");
        }
        collider.enabled = true;

        // Ensure NavMeshSurface exists and build
        NavMeshSurface surface = scenarioFloor.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = scenarioFloor.gameObject.AddComponent<NavMeshSurface>();
            Debug.Log("[Setup] Added NavMeshSurface to Ground");
        }

        surface.BuildNavMesh();
        Debug.Log("[Setup] NavMesh built on Ground");
    }

    private void EnsureAgentsHaveNavMeshComponent()
    {
        EnsureAgentOnCharacter("Goblin_B");
        EnsureAgentOnCharacter("Turtle_dragon");
    }

    private void EnsureAgentOnCharacter(string characterName)
    {
        Transform character = FindObjectByNameInScene(characterName);
        if (character == null)
        {
            Debug.LogWarning("[Setup] Character not found: " + characterName);
            return;
        }

        NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            Debug.Log("[Setup] Character already has NavMeshAgent: " + characterName);
            return;
        }

        agent = character.gameObject.AddComponent<NavMeshAgent>();
        agent.speed = 3.5f;
        agent.angularSpeed = 120f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.1f;
        
        Debug.Log("[Setup] Added NavMeshAgent to: " + characterName);
    }

    private Transform FindObjectByNameInScene(string name)
    {
        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t != null && t.name == name && t.gameObject.scene.IsValid())
            {
                return t;
            }
        }
        return null;
    }
}
