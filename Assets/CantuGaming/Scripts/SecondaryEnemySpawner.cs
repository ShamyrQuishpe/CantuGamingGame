using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public class SecondaryEnemySpawner : MonoBehaviour
{
    [Serializable]
    public class SpawnEntry
    {
        public GameObject prefab;
        [Min(0f)] public float atSeconds;
        public Vector2[] preferredPositions;
    }

    [SerializeField] private SpawnEntry[] schedule;
    [SerializeField] private SquareMover player;
    [SerializeField] private GameOverManager gameOverManager;
    [SerializeField] private GridPathfinder2D navigation;
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private Tilemap obstacleTilemap;
    [SerializeField] private Vector2Int minCell = new Vector2Int(-14, -7);
    [SerializeField] private Vector2Int maxCell = new Vector2Int(13, 6);
    [SerializeField, Min(0f)] private float minPlayerDistance = 4f;
    [SerializeField, Min(0.1f)] private float clearanceRadius = 0.5f;

    private readonly List<Vector2> route = new List<Vector2>();
    private bool[] spawned;
    private float startedAt;
    private float nextAttemptTime;

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<SquareMover>();
        if (gameOverManager == null) gameOverManager = FindAnyObjectByType<GameOverManager>();
        if (navigation == null) navigation = FindAnyObjectByType<GridPathfinder2D>();
        spawned = new bool[schedule == null ? 0 : schedule.Length];
        startedAt = Time.time;
    }

    private void Update()
    {
        if (gameOverManager == null || gameOverManager.IsGameOver || Time.time < nextAttemptTime) return;

        float elapsed = Time.time - startedAt;
        for (int i = 0; i < spawned.Length; i++)
        {
            SpawnEntry entry = schedule[i];
            if (spawned[i] || entry == null || entry.prefab == null || elapsed < entry.atSeconds) continue;
            if (entry.prefab.GetComponent<EnemyStoneTheftOnContact>() != null) continue;

            if (!TryChoosePosition(entry, out Vector2 position))
            {
                nextAttemptTime = Time.time + 0.5f;
                continue;
            }

            Instantiate(entry.prefab, position, Quaternion.identity);
            spawned[i] = true;
        }
    }

    private bool TryChoosePosition(SpawnEntry entry, out Vector2 position)
    {
        if (floorTilemap == null || obstacleTilemap == null || player == null)
        {
            position = Vector2.zero;
            return false;
        }

        if (entry.preferredPositions != null)
        {
            foreach (Vector2 candidate in entry.preferredPositions)
            {
                if (!IsValid(candidate)) continue;
                position = candidate;
                return true;
            }
        }

        for (int attempt = 0; attempt < 100; attempt++)
        {
            int x = UnityEngine.Random.Range(minCell.x, maxCell.x + 1);
            int y = UnityEngine.Random.Range(minCell.y, maxCell.y + 1);
            Vector2 candidate = floorTilemap.GetCellCenterWorld(new Vector3Int(x, y, 0));
            if (!IsValid(candidate)) continue;
            position = candidate;
            return true;
        }

        position = Vector2.zero;
        return false;
    }

    private bool IsValid(Vector2 position)
    {
        if (player == null || floorTilemap == null || obstacleTilemap == null) return false;
        Vector3Int cell = floorTilemap.WorldToCell(position);
        if (cell.x < minCell.x || cell.x > maxCell.x || cell.y < minCell.y || cell.y > maxCell.y ||
            !floorTilemap.HasTile(cell) || obstacleTilemap.HasTile(cell) ||
            Vector2.Distance(position, player.transform.position) < minPlayerDistance ||
            Physics2D.OverlapCircle(position, clearanceRadius) != null) return false;

        return navigation == null || navigation.TryFindPath(position, player.transform.position, route);
    }
}
