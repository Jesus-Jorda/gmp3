using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.InputSystem;

public class TouchInput : MonoBehaviour
{
    private Camera arCamera;
    private NavMeshAgent[] agents;
    private bool initialized = false;
    private bool agentsReleased = false;
    private const float GoblinMarkerXOffset = 0f;
    private const float TurtleMarkerXOffset = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInScene()
    {
        if (FindFirstObjectByType<TouchInput>() != null)
        {
            return;
        }

        GameObject go = new GameObject("TouchInput");
        go.AddComponent<TouchInput>();
        Debug.Log("[TouchInput] Runtime instance created");
    }

    private void Start()
    {
        StartCoroutine(InitializeWhenReady());
    }

    private IEnumerator InitializeWhenReady()
    {
        float timeout = Time.time + 15f;

        while (Time.time < timeout)
        {
            arCamera = Camera.main;
            Transform goblin = FindCharacterByName("Goblin_B");
            Transform turtle = FindCharacterByName("Turtle_dragon");
            Transform ground = FindCharacterByName("Ground");

            bool navMeshReady = false;
            if (ground != null)
            {
                navMeshReady = NavMesh.SamplePosition(ground.position, out _, 5f, NavMesh.AllAreas);
            }

            if (arCamera != null && goblin != null && turtle != null && ground != null && navMeshReady)
            {
                ApplyMarkerAnchorOffset(goblin, GoblinMarkerXOffset);
                ApplyMarkerAnchorOffset(turtle, TurtleMarkerXOffset);

                NavMeshAgent goblinAgent = EnsureAgent(goblin.gameObject);
                NavMeshAgent turtleAgent = EnsureAgent(turtle.gameObject);

                if (goblinAgent == null || turtleAgent == null)
                {
                    yield return null;
                    continue;
                }

                agents = new NavMeshAgent[] { goblinAgent, turtleAgent };
                initialized = true;
                Debug.Log("[TouchInput] Ready: camera, agents and ground found");
                yield break;
            }

            yield return null;
        }

        Debug.LogWarning("[TouchInput] Initialization timeout: could not find all required objects");
    }

    private void Update()
    {
        if (!initialized) return;

        if (!TryGetPressPosition(out Vector2 pressPosition)) return;
        Debug.Log("[TouchInput] Press at " + pressPosition);

        // Raycast from camera at touch position
        Ray ray = arCamera.ScreenPointToRay(pressPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
        if (hits == null || hits.Length == 0)
        {
            return;
        }

        bool foundGround = false;
        Vector3 targetPoint = Vector3.zero;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider != null && hits[i].collider.gameObject.name == "Ground")
            {
                targetPoint = hits[i].point;
                foundGround = true;
                break;
            }
        }

        if (!foundGround)
        {
            Debug.Log("[TouchInput] No Ground hit");
            return;
        }

        // Send all agents to hit position
        foreach (NavMeshAgent agent in agents)
        {
            if (agent == null || !agent.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!agentsReleased)
            {
                if (!ReleaseAgentForNavigation(agent, targetPoint))
                {
                    continue;
                }
            }

            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(agent.transform.position, out NavMeshHit startHit, 2f, NavMesh.AllAreas) ||
                    NavMesh.SamplePosition(targetPoint, out startHit, 2f, NavMesh.AllAreas))
                {
                    agent.Warp(startHit.position);
                }
                else
                {
                    continue;
                }
            }

            if (NavMesh.SamplePosition(targetPoint, out NavMeshHit destinationHit, 1.5f, NavMesh.AllAreas))
            {
                agent.SetDestination(destinationHit.position);
                Debug.Log("[TouchInput] Move " + agent.name + " -> " + destinationHit.position);
            }
        }

        if (!agentsReleased)
        {
            agentsReleased = true;
        }
    }

    private bool TryGetPressPosition(out Vector2 position)
    {
        position = Vector2.zero;

#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            position = Input.mousePosition;
            return true;
        }
        return false;
#else
        // Legacy input path
        if (Input.touchCount > 0)
        {
            UnityEngine.Touch touch = Input.GetTouch(0);
            if (touch.phase == UnityEngine.TouchPhase.Began || touch.phase == UnityEngine.TouchPhase.Stationary)
            {
                position = touch.position;
                return true;
            }
        }

        // New Input System path
        if (Touchscreen.current != null)
        {
            var primary = Touchscreen.current.primaryTouch;
            if (primary != null && primary.press.wasPressedThisFrame)
            {
                position = primary.position.ReadValue();
                return true;
            }
        }

        return false;
#endif
    }

    private NavMeshAgent EnsureAgent(GameObject character)
    {
        NavMeshAgent agent = character.GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = character.AddComponent<NavMeshAgent>();
            if (agent == null)
            {
                return null;
            }
        }

        agent.speed = 3.5f;
        agent.angularSpeed = 180f;
        agent.acceleration = 10f;
        agent.stoppingDistance = 0.05f;
        agent.radius = 0.08f;
        agent.baseOffset = 0f;
        agent.updateUpAxis = false;
        agent.updateRotation = true;
        agent.enabled = false;
        return agent;
    }

    private void ApplyMarkerAnchorOffset(Transform character, float xOffset)
    {
        if (character == null)
        {
            return;
        }

        Transform parent = character.parent;
        if (parent == null)
        {
            return;
        }

        bool looksLikeMarker = parent.name == "ImageTarget" || parent.GetComponent("ImageTargetBehaviour") != null;
        if (!looksLikeMarker)
        {
            return;
        }

        Vector3 local = character.localPosition;
        if (Mathf.Abs(local.x - xOffset) > 0.0001f)
        {
            character.localPosition = new Vector3(xOffset, local.y, local.z);
        }
    }

    private bool ReleaseAgentForNavigation(NavMeshAgent agent, Vector3 targetPoint)
    {
        if (agent == null)
        {
            return false;
        }

        DetachFromMarkerIfNeeded(agent.transform);

        if (!agent.enabled)
        {
            agent.enabled = true;
        }

        if (agent.isOnNavMesh)
        {
            return true;
        }

        if (NavMesh.SamplePosition(agent.transform.position, out NavMeshHit startHit, 2f, NavMesh.AllAreas) ||
            NavMesh.SamplePosition(targetPoint, out startHit, 2f, NavMesh.AllAreas))
        {
            agent.Warp(startHit.position);
            return true;
        }

        return false;
    }

    private void DetachFromMarkerIfNeeded(Transform character)
    {
        if (character == null)
        {
            return;
        }

        Transform parent = character.parent;
        if (parent == null)
        {
            return;
        }

        bool looksLikeMarker = parent.name == "ImageTarget" || parent.GetComponent("ImageTargetBehaviour") != null;
        if (!looksLikeMarker)
        {
            return;
        }

        character.SetParent(null, true);
    }

    private Transform FindCharacterByName(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform t in all)
        {
            if (t != null && t.gameObject.scene.IsValid() && t.name == name)
            {
                Debug.Log("[TouchInput] Found: " + name);
                return t;
            }
        }
        Debug.LogWarning("[TouchInput] Not found: " + name);
        return null;
    }
}
