using System.Collections.Generic;
using UnityEngine;


[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class GuardianDevilPatrol2D : MonoBehaviour
{
    private enum State { Patrol, Chase, Search, Return }

    [Header("Patrulla y detección")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float speed = 3f;
    [SerializeField, Min(0f)] private float detectionRadius = 3f;
    [Tooltip("Distancia a la que deja de perseguir. Mayor que la detección para no parpadear.")]
    [SerializeField, Min(0f)] private float loseRadius = 5f;
    [SerializeField] private bool requireLineOfSight = true;
    [Tooltip("Segundos que sigue buscando después de perder de vista a Cantuña.")]
    [SerializeField, Min(0f)] private float memorySeconds = 2.5f;
    [SerializeField, Min(0f)] private float searchWaitSeconds = 0.8f;
    [Tooltip("Si el camino hasta Cantuña es más largo que esto (en unidades), se rinde.")]
    [SerializeField, Min(1f)] private float maxChasePathLength = 18f;
    [SerializeField] private Vector2[] patrolPoints = { new Vector2(-2f, 0f), new Vector2(2f, 0f) };

    [Header("Navegación")]
    [SerializeField] private GridPathfinder2D navigation;
    [SerializeField, Min(0.1f)] private float repathInterval = 0.35f;
    [SerializeField, Min(0.01f)] private float waypointTolerance = 0.08f;
    [Tooltip("Medio ancho del cuerpo, para recortar esquinas sin rozar paredes.")]
    [SerializeField, Min(0f)] private float bodyRadius = 0.22f;
    [SerializeField, Range(0f, 1f)] private float steeringSmoothing = 0.25f;

    [Header("Atascos")]
    [SerializeField, Min(0.1f)] private float stuckCheckSeconds = 0.45f;
    [SerializeField, Min(0f)] private float stuckMinProgress = 0.12f;

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private float visualAngleOffset;
    [SerializeField, Min(0f)] private float turnSpeed = 720f;

    private Rigidbody2D body;
    private Vector2 patrolOrigin;
    private readonly List<Vector2> waypoints = new List<Vector2>();
    private State state = State.Patrol;
    private int patrolIndex;
    private int waypointIndex;
    private float nextRepathTime;
    private bool hasPath;
    private Vector2 pathDestination;

    private Vector2 lastKnownTargetPosition;
    private float lastSeenTime = float.NegativeInfinity;
    private float searchArrivedTime = -1f;
    private float ignoreTargetUntil;

    private Vector2 stuckCheckPosition;
    private float stuckCheckTime;
    private int stuckStrikes;
    private float unstickUntil;
    private Vector2 unstickDirection;
    private Vector2 currentVelocity;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (loseRadius < detectionRadius) loseRadius = detectionRadius * 1.6f;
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
        stuckCheckPosition = body.position;
        stuckCheckTime = Time.time;
    }

    private void FixedUpdate()
    {
        UpdatePerception();

        Vector2 destination;
        switch (state)
        {
            case State.Chase:
                destination = target.position;
                break;
            case State.Search:
                destination = lastKnownTargetPosition;
                if (Vector2.Distance(body.position, destination) <= Mathf.Max(waypointTolerance, 0.2f))
                {
                    if (searchArrivedTime < 0f) searchArrivedTime = Time.time;
                    Stop();                   
                    if (visual != null) visual.Rotate(0f, 0f, 180f * Time.fixedDeltaTime);
                    if (Time.time - searchArrivedTime >= searchWaitSeconds) GoBackToPatrol();
                    return;
                }
                break;
            default:
                if (patrolPoints == null || patrolPoints.Length == 0)
                {
                    Stop();
                    return;
                }
                destination = PatrolPoint(patrolIndex);
                if (Vector2.Distance(body.position, destination) <= Mathf.Max(waypointTolerance, 0.1f))
                {
                    if (state == State.Return) state = State.Patrol;
                    patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                    ResetPath();
                    destination = PatrolPoint(patrolIndex);
                }
                break;
        }

        FollowDestination(destination);
    }

    private void UpdatePerception()
    {
        if (target == null)
        {
            if (state == State.Chase || state == State.Search) GoBackToPatrol();
            return;
        }

        Vector2 targetPosition = target.position;
        float distance = Vector2.Distance(body.position, targetPosition);
        bool chasing = state == State.Chase;
        bool inRange = distance <= (chasing ? loseRadius : detectionRadius);
        bool visible = inRange && Time.time >= ignoreTargetUntil && (!requireLineOfSight || navigation == null || !navigation.IsReady ||
            navigation.HasLineOfSight(body.position, targetPosition));

        if (visible)
        {
            lastKnownTargetPosition = targetPosition;
            lastSeenTime = Time.time;
            if (!chasing) ChangeState(State.Chase);
            return;
        }

        if (chasing)
        {
            // Lo perdió: si fue hace poco, va a buscarlo donde lo vio por última vez.
            if (distance > loseRadius || memorySeconds <= 0f) GoBackToPatrol();
            else
            {
                ChangeState(State.Search);
                searchArrivedTime = -1f;
            }
        }
        else if (state == State.Search && Time.time - lastSeenTime > memorySeconds)
        {
            GoBackToPatrol();
        }
    }

    
    private void GiveUpChase()
    {
        ignoreTargetUntil = Time.time + 1.5f;
        GoBackToPatrol();
    }

    private void GoBackToPatrol()
    {
        ChangeState(State.Return);
        SelectNearestPatrolPoint();
    }

    private void ChangeState(State nextState)
    {
        if (state == nextState) return;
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

    private void Repath(Vector2 destination)
    {
        bool chasing = state == State.Chase || state == State.Search;
        hasPath = navigation.TryFindPath(body.position, destination, waypoints, chasing);
        waypointIndex = 0;
        pathDestination = destination;

        if (hasPath && state == State.Chase && PathLength() > maxChasePathLength)
        {
            
            GiveUpChase();
            hasPath = navigation.TryFindPath(body.position, PatrolPoint(patrolIndex), waypoints, false);
            pathDestination = PatrolPoint(patrolIndex);
        }

        if (!hasPath && !chasing && patrolPoints != null)
        {
            for (int offset = 1; offset < patrolPoints.Length; offset++)
            {
                int candidate = (patrolIndex + offset) % patrolPoints.Length;
                Vector2 candidatePosition = PatrolPoint(candidate);
                if (!navigation.TryFindPath(body.position, candidatePosition, waypoints, false)) continue;
                patrolIndex = candidate;
                pathDestination = candidatePosition;
                hasPath = true;
                break;
            }
        }

        nextRepathTime = Time.time + repathInterval;
    }

    private float PathLength()
    {
        float length = 0f;
        Vector2 previous = body.position;
        foreach (Vector2 point in waypoints)
        {
            length += Vector2.Distance(previous, point);
            previous = point;
        }
        return length;
    }

    private void FollowDestination(Vector2 destination)
    {
        bool useNavigation = navigation != null && navigation.IsReady;

        
        if (useNavigation && (Time.time >= nextRepathTime || (destination - pathDestination).sqrMagnitude > 0.5f))
            Repath(destination);

        if (UpdateStuck()) return;

        Vector2 nextPosition;
        if (useNavigation && hasPath)
        {
            float tolerance = Mathf.Max(waypointTolerance, 0.1f);
            while (waypointIndex < waypoints.Count &&
                   Vector2.Distance(body.position, waypoints[waypointIndex]) <= tolerance)
                waypointIndex++;

            for (int i = Mathf.Min(waypoints.Count - 1, waypointIndex + 6); i > waypointIndex; i--)
            {
                if (!navigation.HasClearPath(body.position, waypoints[i], bodyRadius)) continue;
                waypointIndex = i;
                break;
            }

            if (waypointIndex < waypoints.Count) nextPosition = waypoints[waypointIndex];
            else if (navigation.HasClearPath(body.position, destination, bodyRadius)) nextPosition = destination;
            else
            {
                
                Stop();
                return;
            }
        }
        else if (useNavigation)
        {
            if (!navigation.HasClearPath(body.position, destination, bodyRadius))
            {
                Stop();
                if (state == State.Chase || state == State.Search) GiveUpChase();
                return;
            }
            nextPosition = destination;
        }
        else nextPosition = destination;

        MoveTowards(nextPosition);
    }

    private void MoveTowards(Vector2 nextPosition)
    {
        Vector2 delta = nextPosition - body.position;
        float distance = delta.magnitude;
        if (distance <= 0.01f)
        {
            Stop();
            return;
        }

        Vector2 direction = delta / distance;
        Vector2 desired = direction * Mathf.Min(speed, distance / Time.fixedDeltaTime);
        currentVelocity = Vector2.Lerp(desired, currentVelocity, steeringSmoothing);
        body.linearVelocity = currentVelocity;
        RotateVisual(currentVelocity);
    }

    
    private bool UpdateStuck()
    {
        if (Time.time < unstickUntil)
        {
            body.linearVelocity = unstickDirection * speed;
            RotateVisual(unstickDirection);
            return true;
        }

        if (Time.time - stuckCheckTime < stuckCheckSeconds) return false;

        float moved = Vector2.Distance(body.position, stuckCheckPosition);
        bool wantsToMove = currentVelocity.sqrMagnitude > 0.25f;
        stuckCheckPosition = body.position;
        stuckCheckTime = Time.time;

        if (!wantsToMove || moved >= stuckMinProgress)
        {
            stuckStrikes = 0;
            return false;
        }

        stuckStrikes++;
        nextRepathTime = 0f;
        if (stuckStrikes < 2) return false;

        Vector2 forward = currentVelocity.normalized;
        Vector2 side = Random.value < 0.5f ? new Vector2(-forward.y, forward.x) : new Vector2(forward.y, -forward.x);
        unstickDirection = (side - forward * 0.5f).normalized;
        if (navigation != null && navigation.IsReady &&
            !navigation.IsWalkableWorld(body.position + unstickDirection * 0.4f))
            unstickDirection = -unstickDirection;
        unstickUntil = Time.time + 0.2f;
        stuckStrikes = 0;
        ResetPath();
        return true;
    }

    private void RotateVisual(Vector2 direction)
    {
        if (visual == null || direction.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + visualAngleOffset;
        visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.Euler(0f, 0f, angle),
            turnSpeed * Time.fixedDeltaTime);
    }

    private void Stop()
    {
        currentVelocity = Vector2.zero;
        body.linearVelocity = Vector2.zero;
    }

    private void OnDisable()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(loseRadius, detectionRadius));

        if (Application.isPlaying && waypoints.Count > 0)
        {
            Gizmos.color = Color.cyan;
            Vector2 previous = transform.position;
            for (int i = waypointIndex; i < waypoints.Count; i++)
            {
                Gizmos.DrawLine(previous, waypoints[i]);
                previous = waypoints[i];
            }
        }

        if (patrolPoints == null || patrolPoints.Length == 0) return;
        Gizmos.color = Color.yellow;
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
