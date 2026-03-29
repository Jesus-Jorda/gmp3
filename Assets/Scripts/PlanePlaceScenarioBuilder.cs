using UnityEngine;
using Unity.AI.Navigation;
using UnityEngine.AI;
using System.Reflection;

public class PlanePlaceScenarioBuilder : MonoBehaviour
{
    [SerializeField] private Vector2 floorSize = new Vector2(4.5f, 3.2f);
    [SerializeField] private float floorThickness = 0.02f;
    [SerializeField] private bool buildNavMesh = true;
    private GameObject scenarioRoot;
    private Renderer[] scenarioRenderers;
    private Collider[] scenarioColliders;

    private void Awake()
    {
        CreateScenario();
    }

    private void Update()
    {
        if (scenarioRoot == null)
        {
            return;
        }

        ApplyTrackingVisibility(IsTracked());
    }

    private void CreateScenario()
    {
        Debug.Log("[Scenario] Creating scenario on marker: " + gameObject.name);
        
        // Clean old scenario
        Transform oldScenario = transform.Find("AR_Scenario");
        if (oldScenario != null)
            Destroy(oldScenario.gameObject);

        // Create root
        scenarioRoot = new GameObject("AR_Scenario");
        scenarioRoot.transform.SetParent(transform, false);

        // Create floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Ground";
        floor.transform.SetParent(scenarioRoot.transform, false);
        floor.transform.localPosition = new Vector3(0, -floorThickness * 0.5f, 0);
        floor.transform.localScale = new Vector3(floorSize.x, floorThickness, floorSize.y);

        // Remove default colliders from primitive
        Collider[] colliders = floor.GetComponents<Collider>();
        foreach (Collider c in colliders)
        {
            if (!(c is BoxCollider))
                Destroy(c);
        }

        // Ensure BoxCollider exists
        BoxCollider boxCollider = floor.GetComponent<BoxCollider>();
        if (boxCollider == null)
            boxCollider = floor.AddComponent<BoxCollider>();
        boxCollider.enabled = true;

        // Add material
        Renderer renderer = floor.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(0.35f, 0.62f, 0.36f);
            renderer.sharedMaterial = mat;
        }

        // Add NavMesh
        NavMeshSurface surface = floor.GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = floor.AddComponent<NavMeshSurface>();
        }
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        if (buildNavMesh)
        {
            surface.BuildNavMesh();
            Debug.Log("[Scenario] NavMesh built successfully");
        }

        scenarioRenderers = scenarioRoot.GetComponentsInChildren<Renderer>(true);
        scenarioColliders = scenarioRoot.GetComponentsInChildren<Collider>(true);
        ApplyTrackingVisibility(IsTracked());

        Debug.Log("[Scenario] Created with floor at " + floor.transform.position);
    }

    private void ApplyTrackingVisibility(bool visible)
    {
        if (scenarioRenderers != null)
        {
            for (int i = 0; i < scenarioRenderers.Length; i++)
            {
                if (scenarioRenderers[i] != null)
                {
                    scenarioRenderers[i].enabled = visible;
                }
            }
        }

        if (scenarioColliders != null)
        {
            for (int i = 0; i < scenarioColliders.Length; i++)
            {
                if (scenarioColliders[i] != null)
                {
                    scenarioColliders[i].enabled = visible;
                }
            }
        }
    }

    private bool IsTracked()
    {
        Component observer = GetComponent("ObserverBehaviour");
        if (observer == null)
        {
            observer = GetComponent("ImageTargetBehaviour");
        }

        if (observer == null)
        {
            return false;
        }

        PropertyInfo statusProperty = observer.GetType().GetProperty("TargetStatus");
        if (statusProperty == null)
        {
            return false;
        }

        object targetStatus = statusProperty.GetValue(observer, null);
        if (targetStatus == null)
        {
            return false;
        }

        PropertyInfo trackingStateProperty = targetStatus.GetType().GetProperty("Status");
        if (trackingStateProperty == null)
        {
            return false;
        }

        object statusValue = trackingStateProperty.GetValue(targetStatus, null);
        if (statusValue == null)
        {
            return false;
        }

        string state = statusValue.ToString();
        return state == "TRACKED" || state == "EXTENDED_TRACKED" || state == "LIMITED";
    }
}
