using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;


public class GridPathfinder2D : MonoBehaviour
{
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap obstacleTilemap;
    [Tooltip("Celdas alrededor en las que se busca un lugar caminable si el punto cae en una pared.")]
    [SerializeField, Range(0, 4)] private int snapSearchRadius = 2;
    [Tooltip("Límite de celdas exploradas por búsqueda, por seguridad.")]
    [SerializeField, Min(50)] private int maxExploredCells = 5000;

    private const float DiagonalCost = 1.41421356f;

    private static readonly Vector3Int[] Directions =
    {
        new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0),
        new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0),
        new Vector3Int(1, 1, 0), new Vector3Int(1, -1, 0),
        new Vector3Int(-1, 1, 0), new Vector3Int(-1, -1, 0)
    };

    private readonly List<Vector3Int> open = new List<Vector3Int>();
    private readonly HashSet<Vector3Int> closed = new HashSet<Vector3Int>();
    private readonly Dictionary<Vector3Int, Vector3Int> previous = new Dictionary<Vector3Int, Vector3Int>();
    private readonly Dictionary<Vector3Int, float> cost = new Dictionary<Vector3Int, float>();
    private readonly Queue<Vector3Int> frontier = new Queue<Vector3Int>();

    public bool IsReady => floorTilemap != null && obstacleTilemap != null;

    
    public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> waypoints)
    {
        return TryFindPath(from, to, waypoints, false);
    }

    
    public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> waypoints, bool allowPartial)
    {
        waypoints.Clear();
        if (!IsReady) return false;

        if (!TrySnap(floorTilemap.WorldToCell(from), out Vector3Int start)) return false;
        Vector3Int rawGoal = floorTilemap.WorldToCell(to);
        bool goalOk = TrySnap(rawGoal, out Vector3Int goal);
        if (!goalOk && !allowPartial) return false;
        if (!goalOk) goal = rawGoal;

        bool startWasSnapped = start != floorTilemap.WorldToCell(from);

        Vector3Int reached = AStar(start, goal);
        if (reached != goal && !allowPartial) return false;

        
        if (startWasSnapped) waypoints.Add(floorTilemap.GetCellCenterWorld(start));
        BuildPath(start, reached, waypoints);
        return waypoints.Count > 0 || reached == start;
    }

    public bool TryFindFleePath(Vector2 from, Vector2 threat, List<Vector2> waypoints)
    {
        waypoints.Clear();
        if (!IsReady) return false;
        if (!TrySnap(floorTilemap.WorldToCell(from), out Vector3Int start)) return false;

        
        Vector3Int threatCell = floorTilemap.WorldToCell(threat);
        ExploreAll(start, threatCell == start ? (Vector3Int?)null : threatCell);

        Vector3Int best = start;
        float bestDistance = ((Vector2)floorTilemap.GetCellCenterWorld(start) - threat).sqrMagnitude;
        foreach (Vector3Int cell in previous.Keys)
        {
            float distance = ((Vector2)floorTilemap.GetCellCenterWorld(cell) - threat).sqrMagnitude;
            if (distance <= bestDistance + 0.01f) continue;
            best = cell;
            bestDistance = distance;
        }

        BuildPath(start, best, waypoints);
        return true;
    }

    public bool IsWalkableWorld(Vector2 position)
    {
        return IsReady && IsWalkable(floorTilemap.WorldToCell(position));
    }

    
    public bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        if (!IsReady) return true;
        Vector3 cellSize = floorTilemap.layoutGrid != null ? floorTilemap.layoutGrid.cellSize : Vector3.one;
        float step = Mathf.Max(0.05f, Mathf.Min(cellSize.x, cellSize.y) * 0.25f);
        float length = Vector2.Distance(from, to);
        int samples = Mathf.Max(1, Mathf.CeilToInt(length / step));
        Vector3Int last = new Vector3Int(int.MinValue, 0, 0);
        for (int i = 0; i <= samples; i++)
        {
            Vector3Int cell = floorTilemap.WorldToCell(Vector2.Lerp(from, to, i / (float)samples));
            if (cell == last) continue;
            last = cell;
            if (!IsWalkable(cell)) return false;
        }
        return true;
    }

    
    public bool HasClearPath(Vector2 from, Vector2 to, float radius)
    {
        if (!HasLineOfSight(from, to)) return false;
        if (radius <= 0f) return true;
        Vector2 direction = to - from;
        if (direction.sqrMagnitude < 0.0001f) return true;
        Vector2 side = new Vector2(-direction.y, direction.x).normalized * radius;
        return HasLineOfSight(from + side, to + side) && HasLineOfSight(from - side, to - side);
    }

    private bool TrySnap(Vector3Int cell, out Vector3Int result)
    {
        result = cell;
        if (IsWalkable(cell)) return true;

        float best = float.PositiveInfinity;
        bool found = false;
        for (int r = 1; r <= snapSearchRadius && !found; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                for (int y = -r; y <= r; y++)
                {
                    if (Mathf.Abs(x) != r && Mathf.Abs(y) != r) continue;
                    Vector3Int candidate = cell + new Vector3Int(x, y, 0);
                    if (!IsWalkable(candidate)) continue;
                    float distance = x * x + y * y;
                    if (distance >= best) continue;
                    best = distance;
                    result = candidate;
                    found = true;
                }
            }
        }
        return found;
    }

    
    private Vector3Int AStar(Vector3Int start, Vector3Int goal)
    {
        open.Clear();
        closed.Clear();
        previous.Clear();
        cost.Clear();

        open.Add(start);
        previous[start] = start;
        cost[start] = 0f;

        Vector3Int closest = start;
        float closestH = Heuristic(start, goal);
        int explored = 0;

        while (open.Count > 0 && explored < maxExploredCells)
        {
            int bestIndex = 0;
            float bestF = float.PositiveInfinity;
            for (int i = 0; i < open.Count; i++)
            {
                float f = cost[open[i]] + Heuristic(open[i], goal);
                if (f < bestF) { bestF = f; bestIndex = i; }
            }

            Vector3Int current = open[bestIndex];
            open[bestIndex] = open[open.Count - 1];
            open.RemoveAt(open.Count - 1);
            if (!closed.Add(current)) continue;
            explored++;

            if (current == goal) return goal;

            float h = Heuristic(current, goal);
            if (h < closestH) { closestH = h; closest = current; }

            foreach (Vector3Int step in Directions)
            {
                Vector3Int next = current + step;
                if (closed.Contains(next) || !CanStep(current, step, null)) continue;

                float nextCost = cost[current] + (step.x != 0 && step.y != 0 ? DiagonalCost : 1f);
                if (cost.TryGetValue(next, out float known) && known <= nextCost) continue;

                cost[next] = nextCost;
                previous[next] = current;
                open.Add(next);
            }
        }
        return closest;
    }

    private void ExploreAll(Vector3Int start, Vector3Int? blockedCell)
    {
        frontier.Clear();
        previous.Clear();
        frontier.Enqueue(start);
        previous.Add(start, start);

        while (frontier.Count > 0 && previous.Count < maxExploredCells)
        {
            Vector3Int current = frontier.Dequeue();
            foreach (Vector3Int step in Directions)
            {
                Vector3Int next = current + step;
                if (previous.ContainsKey(next) || !CanStep(current, step, blockedCell)) continue;
                previous.Add(next, current);
                frontier.Enqueue(next);
            }
        }
    }

    private bool CanStep(Vector3Int current, Vector3Int step, Vector3Int? blockedCell)
    {
        Vector3Int next = current + step;
        if (next == blockedCell || !IsWalkable(next)) return false;

        
        if (step.x != 0 && step.y != 0)
        {
            Vector3Int horizontal = current + new Vector3Int(step.x, 0, 0);
            Vector3Int vertical = current + new Vector3Int(0, step.y, 0);
            if (!IsWalkable(horizontal) || horizontal == blockedCell ||
                !IsWalkable(vertical) || vertical == blockedCell) return false;
        }
        return true;
    }

    private static float Heuristic(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return Mathf.Max(dx, dy) + (DiagonalCost - 1f) * Mathf.Min(dx, dy);
    }

    private void BuildPath(Vector3Int start, Vector3Int goal, List<Vector2> waypoints)
    {
        int insertAt = waypoints.Count;
        for (Vector3Int cell = goal; cell != start; cell = previous[cell])
            waypoints.Insert(insertAt, floorTilemap.GetCellCenterWorld(cell));
    }

    private bool IsWalkable(Vector3Int cell)
    {
        return floorTilemap.HasTile(cell) && !obstacleTilemap.HasTile(cell);
    }
}
