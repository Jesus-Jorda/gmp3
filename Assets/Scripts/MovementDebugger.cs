using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class MovementDebugger : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        Debug.Log("==================== MOVEMENT DEBUGGER INIT ====================");
        
        // Check 1: NavMesh exists
        NavMeshHit hit;
        bool navMeshExists = NavMesh.SamplePosition(Vector3.zero, out hit, 100f, NavMesh.AllAreas);
        Debug.Log("[DEBUGGER] NavMesh exists: " + navMeshExists);
        
        // Check 2: Find and check Goblin_B
        Transform goblin = FindCharacter("Goblin_B");
        if (goblin != null)
        {
            Debug.Log("[DEBUGGER] Goblin_B found at: " + goblin.position);
            NavMeshAgent agent = goblin.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Debug.Log("[DEBUGGER] Goblin_B has NavMeshAgent - isOnNavMesh: " + agent.isOnNavMesh);
            }
            else
            {
                Debug.LogWarning("[DEBUGGER] Goblin_B MISSING NavMeshAgent!");
            }
        }
        else
        {
            Debug.LogError("[DEBUGGER] Goblin_B NOT FOUND!");
        }
        
        // Check 3: Find and check Turtle_dragon
        Transform turtle = FindCharacter("Turtle_dragon");
        if (turtle != null)
        {
            Debug.Log("[DEBUGGER] Turtle_dragon found at: " + turtle.position);
            NavMeshAgent agent = turtle.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Debug.Log("[DEBUGGER] Turtle_dragon has NavMeshAgent - isOnNavMesh: " + agent.isOnNavMesh);
            }
            else
            {
                Debug.LogWarning("[DEBUGGER] Turtle_dragon MISSING NavMeshAgent!");
            }
        }
        else
        {
            Debug.LogError("[DEBUGGER] Turtle_dragon NOT FOUND!");
        }
        
        // Check 4: Find main camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            Debug.Log("[DEBUGGER] Main camera found: " + cam.name);
        }
        else
        {
            Debug.LogError("[DEBUGGER] Main camera NOT FOUND!");
        }
        
        // Check 5: Find Ground floor
        Transform ground = FindCharacter("Ground");
        if (ground != null)
        {
            Debug.Log("[DEBUGGER] Ground found at: " + ground.position);
            NavMeshSurface surface = ground.GetComponent<NavMeshSurface>();
            if (surface != null)
            {
                Debug.Log("[DEBUGGER] Ground has NavMeshSurface");
            }
            else
            {
                Debug.LogWarning("[DEBUGGER] Ground MISSING NavMeshSurface!");
            }
        }
        else
        {
            Debug.LogWarning("[DEBUGGER] Ground not found (should be created by PlanePlaceScenarioBuilder)");
        }
        
        Debug.Log("==================== END DEBUGGER INIT ====================");
    }
    
    private static Transform FindCharacter(string characterName)
    {
        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform t in allTransforms)
        {
            if (t != null && t.gameObject.scene.IsValid() && t.name == characterName)
            {
                return t;
            }
        }
        return null;
    }
}
