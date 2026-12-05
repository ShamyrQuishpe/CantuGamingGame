using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class GuardianDevilPatrol2D : MonoBehaviour
{
    private enum State { Patrol, Chase, Return }

    [Header("Patrulla y detección")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float speed = 3f;
    [SerializeField, Min(0f)] private float detectionRadius = 3f;
    [SerializeField] private Vector2[] patrolPoints = { new Vector2(-2f, 0f), new Vector2(2f, 0f) };

    [Header("Navegación")]
    [SerializeField] private GridPathfinder2D navigation;
    [SerializeField, Min(0.1f)] private float repathInterval = 0.35f;
    [SerializeField, Min(0.01f)] private float waypointTolerance = 0.08f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float visualAngleOffset;

    private Rigidbody2D body;
    private Vector2 patrolOrigin;
    private readonly List<Vector2> waypoints = new List<Vector2>();
    private State state = State.Patrol;
    private int patrolIndex;
    private int waypointIndex;
    private float nextRepathTime;
    private bool hasPath;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        patrolOrigin = transform.position;
        if (target == null)
        {
            SquareMover player = FindAnyObjectByType<SquareMover>();
            if (player != null) target = player.transform;
        }
        if (navigation == null) navigation = FindAnyObjectByType<GridPathfinder2D>();
    }

    private void FixedUpdate()
    {
        bool playerInRange = target != null &&
            ((Vector2)target.position - body.position).sqrMagnitude <= detectionRadius * detectionRadius;

        if (playerInRange && state != State.Chase) ChangeState(State.Chase);
        else if (!playerInRange && state == State.Chase)
        {
            ChangeState(State.Return);
            SelectNearestPatrolPoint();
        }

        if (state == State.Chase)
        {
            FollowDestination(target.position);
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 destination = PatrolPoint(patrolIndex);
        if (Vector2.Distance(body.position, destination) <= waypointTolerance)
        {
            if (state == State.Return) ChangeState(State.Patrol);
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            ResetPath();
            destination = PatrolPoint(patrolIndex);
        }

        FollowDestination(destination);
    }

    private void ChangeState(State nextState)
    {
        state = nextState;
        ResetPath();
    }

    private void ResetPath()
    {
        waypoints.Clear();
        waypointIndex = 0;
        hasPath = false;
        nextRepathTime = 0f;
    }

    private Vector2 PatrolPoint(int index)
    {
        return patrolOrigin + patrolPoints[index];
    }

    private void SelectNearestPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            float distance = (body.position - PatrolPoint(i)).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            patrolIndex = i;
        }
    }

    private void FollowDestination(Vector2 destination)
    {
        if (navigation != null && Time.time >= nextRepathTime)
        {
            hasPath = navigation.TryFindPath(body.position, destination, waypoints);
            waypointIndex = 0;

            // Un punto fuera del suelo o aislado no debe detener toda la patrulla.
            if (!hasPath && state != State.Chase)
            {
                for (int offset = 1; offset < patrolPoints.Length; offset++)
                {
                    int candidate = (patrolIndex + offset) % patrolPoints.Length;
                    Vector2 candidatePosition = PatrolPoint(candidate);
                    if (!navigation.TryFindPath(body.position, candidatePosition, waypoints)) continue;
                    patrolIndex = candidate;
                    destination = candidatePosition;
                    hasPath = true;
                    break;
                }
            }
            nextRepathTime = Time.time + repathInterval;
        }

        if (navigation != null && !hasPath)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        while (waypointIndex < waypoints.Count &&
               Vector2.Distance(body.position, waypoints[waypointIndex]) <= waypointTolerance)
            waypointIndex++;

        Vector2 nextPosition = waypointIndex < waypoints.Count ? waypoints[waypointIndex] : destination;
        Vector2 delta = nextPosition - body.position;
        float distance = delta.magnitude;
        if (distance <= waypointTolerance)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = delta / distance;
        body.linearVelocity = direction * Mathf.Min(speed, distance / Time.fixedDeltaTime);
        if (visual != null)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            visual.rotation = Quaternion.Euler(0f, 0f, angle + visualAngleOffset);
        }
    }

    private void OnDisable()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Vector2 origin = Application.isPlaying ? patrolOrigin : (Vector2)transform.position;
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Vector2 point = origin + patrolPoints[i];
            Vector2 next = origin + patrolPoints[(i + 1) % patrolPoints.Length];
            Gizmos.DrawSphere(point, 0.12f);
            Gizmos.DrawLine(point, next);
        }
    }
}
