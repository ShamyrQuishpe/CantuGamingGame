using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class SecondSceneBuilder
{
    private const string OriginalPath = "Assets/CantuGaming/Scenes/Plaza.unity";
    private const string SecondPath = "Assets/CantuGaming/Scenes/Barrio.unity";

    [MenuItem("CantuGaming/Crear escenario Barrio")]
    private static void CreateBarrio()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SecondPath) != null)
        {
            Debug.LogWarning("Barrio ya existe; no se sobrescribió la escena.");
            return;
        }

        TileBase planter = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/CantuGaming/Tiles/PlanterStone.asset");
        GameObject fastDevil = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CantuGaming/Prefabs/FastDevil.prefab");
        GameObject guardianDevil = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CantuGaming/Prefabs/GuardianDevil.prefab");
        if (planter == null || fastDevil == null || guardianDevil == null ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(OriginalPath) == null)
        {
            Debug.LogError("Faltan recursos para construir Barrio.");
            return;
        }

        if (!AssetDatabase.CopyAsset(OriginalPath, SecondPath))
        {
            Debug.LogError("No se pudo copiar Plaza.");
            return;
        }
        AssetDatabase.Refresh();

        Scene scene = EditorSceneManager.OpenScene(SecondPath, OpenSceneMode.Single);
        Tilemap floor = GameObject.Find("Suelo")?.GetComponent<Tilemap>();
        Tilemap obstacles = GameObject.Find("Muros y jardineras")?.GetComponent<Tilemap>();
        Tilemap decoration = GameObject.Find("Decoracion")?.GetComponent<Tilemap>();
        SquareMover player = UnityEngine.Object.FindAnyObjectByType<SquareMover>();
        EnemyChase2D mainDevil = UnityEngine.Object.FindAnyObjectByType<EnemyChase2D>();
        GridPathfinder2D navigation = UnityEngine.Object.FindAnyObjectByType<GridPathfinder2D>();
        GameOverManager gameOver = UnityEngine.Object.FindAnyObjectByType<GameOverManager>();
        CameraFollow2D cameraFollow = UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>();
        if (floor == null || obstacles == null || player == null || mainDevil == null ||
            navigation == null || gameOver == null || cameraFollow == null)
        {
            Debug.LogError("La copia de Plaza no tiene todos los componentes esperados.");
            return;
        }

        // Conserva el perímetro y la construcción norte; cambia las jardineras interiores.
        for (int x = -14; x <= 13; x++)
            for (int y = -7; y <= 3; y++)
                obstacles.SetTile(new Vector3Int(x, y, 0), null);

        PaintBlock(obstacles, decoration, planter, -12, -6, 2, 3);
        PaintBlock(obstacles, decoration, planter, 5, 11, 2, 3);
        PaintBlock(obstacles, decoration, planter, -1, 1, -2, 0);
        PaintBlock(obstacles, decoration, planter, -8, -6, -5, -3);
        PaintBlock(obstacles, decoration, planter, 4, 6, -5, -3);

        player.transform.position = new Vector3(-10.5f, -5.5f, 0f);
        mainDevil.transform.position = new Vector3(10.5f, 4.5f, 0f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(mainDevil.transform);
        StoneFollowAnchor stone = UnityEngine.Object.FindAnyObjectByType<StoneFollowAnchor>();
        if (stone != null && stone.Anchor != null)
            stone.transform.SetPositionAndRotation(stone.Anchor.position, stone.Anchor.rotation);

        SerializedObject cameraData = new SerializedObject(cameraFollow);
        cameraData.FindProperty("boundsTilemap").objectReferenceValue = floor;
        cameraData.ApplyModifiedPropertiesWithoutUndo();

        GameObject spawnerObject = new GameObject("Generador de diablos secundarios");
        SecondaryEnemySpawner spawner = spawnerObject.AddComponent<SecondaryEnemySpawner>();
        SerializedObject data = new SerializedObject(spawner);
        data.FindProperty("player").objectReferenceValue = player;
        data.FindProperty("gameOverManager").objectReferenceValue = gameOver;
        data.FindProperty("navigation").objectReferenceValue = navigation;
        data.FindProperty("floorTilemap").objectReferenceValue = floor;
        data.FindProperty("obstacleTilemap").objectReferenceValue = obstacles;
        SerializedProperty schedule = data.FindProperty("schedule");
        schedule.arraySize = 2;
        SetSpawn(schedule.GetArrayElementAtIndex(0), fastDevil, 15f,
            new Vector2(-10.5f, 4.5f), new Vector2(10.5f, -5.5f));
        SetSpawn(schedule.GetArrayElementAtIndex(1), guardianDevil, 35f,
            new Vector2(9.5f, -5.5f), new Vector2(-3.5f, 3.5f));
        data.ApplyModifiedPropertiesWithoutUndo();

        if (!Validate(floor, obstacles, navigation, player, mainDevil)) return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.Add(new EditorBuildSettingsScene(SecondPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Barrio creado y agregado a Build Profiles después de Plaza.");
    }

    private static void PaintBlock(Tilemap obstacles, Tilemap decoration, TileBase tile,
        int minX, int maxX, int minY, int maxY)
    {
        for (int x = minX; x <= maxX; x++)
            for (int y = minY; y <= maxY; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                obstacles.SetTile(cell, tile);
                if (decoration != null) decoration.SetTile(cell, null);
            }
    }

    private static void SetSpawn(SerializedProperty entry, GameObject prefab, float seconds,
        Vector2 first, Vector2 second)
    {
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("atSeconds").floatValue = seconds;
        SerializedProperty positions = entry.FindPropertyRelative("preferredPositions");
        positions.arraySize = 2;
        positions.GetArrayElementAtIndex(0).vector2Value = first;
        positions.GetArrayElementAtIndex(1).vector2Value = second;
    }

    private static bool Validate(Tilemap floor, Tilemap obstacles,
        GridPathfinder2D navigation, SquareMover player, EnemyChase2D mainDevil)
    {
        if (UnityEngine.Object.FindObjectsByType<StoneFollowAnchor>().Length != 1 ||
            UnityEngine.Object.FindObjectsByType<GameOverManager>().Length != 1 ||
            UnityEngine.Object.FindObjectsByType<ScoreManager>().Length != 1)
        {
            Debug.LogError("Barrio debe conservar una piedra, un GameOverManager y un ScoreManager.");
            return false;
        }

        Vector2[] positions =
        {
            player.transform.position, mainDevil.transform.position,
            new Vector2(-10.5f, 4.5f), new Vector2(10.5f, -5.5f),
            new Vector2(9.5f, -5.5f), new Vector2(-3.5f, 3.5f)
        };
        List<Vector2> route = new List<Vector2>();
        foreach (Vector2 position in positions)
        {
            Vector3Int cell = floor.WorldToCell(position);
            if (!floor.HasTile(cell) || obstacles.HasTile(cell) ||
                !navigation.TryFindPath(player.transform.position, position, route))
            {
                Debug.LogError("Punto de aparición sin suelo o ruta válida: " + position);
                return false;
            }
        }
        return true;
    }
}
