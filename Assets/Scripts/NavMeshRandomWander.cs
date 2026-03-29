using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class NavMeshRandomWander : MonoBehaviour
{
    [Header("Wander")]
    [SerializeField] private float wanderRadius = 0.4f;
    [SerializeField] private float minWaitTime = 0.6f;
    [SerializeField] private float maxWaitTime = 1.5f;
    [SerializeField] private float navMeshSampleDistance = 1.0f;

    [Header("External Command")]
    [SerializeField] private float externalCommandCooldown = 2.0f;

    private NavMeshAgent agent;
    private float nextMoveTime;
    private float externalOverrideUntil;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void OnEnable()
    {
        ScheduleNextMove();
    }

    private void Update()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        if (Time.time < externalOverrideUntil)
        {
            return;
        }

        if (Time.time < nextMoveTime)
        {
            return;
        }

        if (agent.pathPending)
        {
            return;
        }

        if (agent.remainingDistance > agent.stoppingDistance + 0.02f)
        {
            return;
        }

        Vector3 candidate = transform.position + Random.insideUnitSphere * wanderRadius;
        if (TryGetNavMeshPoint(candidate, out Vector3 destination))
        {
            agent.SetDestination(destination);
        }

        ScheduleNextMove();
    }

    public void SetExternalDestination(Vector3 worldPosition)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        if (TryGetNavMeshPoint(worldPosition, out Vector3 destination))
        {
            agent.SetDestination(destination);
            externalOverrideUntil = Time.time + externalCommandCooldown;
            ScheduleNextMove();
        }
    }

    private bool TryGetNavMeshPoint(Vector3 worldPosition, out Vector3 navPoint)
    {
        if (NavMesh.SamplePosition(worldPosition, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
        {
            navPoint = hit.position;
            return true;
        }

        navPoint = transform.position;
        return false;
    }

    private void ScheduleNextMove()
    {
        nextMoveTime = Time.time + Random.Range(minWaitTime, maxWaitTime);
    }
}
