using UnityEditor;
using UnityEngine;

// Menú: CantuGaming > Poner arte a enemigos
// Reemplaza el cubito azul (FastDevil) y el verde (GuardianDevil) por un personaje
// animado (PSB o PNG). Por defecto usa el Diablo recoloreado mientras no haya arte propio.
public class EnemyArtInstaller : EditorWindow
{
    private const string FastDevilPath = "Assets/CantuGaming/Prefabs/FastDevil.prefab";
    private const string GuardianPath = "Assets/CantuGaming/Prefabs/GuardianDevil.prefab";
    private const string DefaultArtPath = "Assets/CantuGaming/Art/Diablo.psb";
    private const string DefaultControllerPath = "Assets/CantuGaming/Scripts/Diablo.controller";
    private const string ArtChildName = "Arte";
    private const string DrawnFolder = "Assets/CantuGaming/Art/Personajes";

    [System.Serializable]
    private class Entry
    {
        public string label;
        public string prefabPath;
        public GameObject art;
        public RuntimeAnimatorController controller;
        public Color tint;
        public float worldSize;
        public float angleOffset = -90f;
        public float animationSpeed = 1f;
        public bool aura = true;
        public Color auraColor;
        public bool useDrawn = true;
        public string framePrefix;
        public Sprite[] frames;
        public float fps = 10f;
    }

    private Entry fast;
    private Entry guardian;

    [MenuItem("CantuGaming/Poner arte a enemigos")]
    private static void Open()
    {
        GetWindow<EnemyArtInstaller>("Arte de enemigos");
    }

    private void OnEnable()
    {
        GameObject art = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultArtPath);
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DefaultControllerPath);
        fast ??= new Entry
        {
            label = "Diablillo veloz (cubito azul)", prefabPath = FastDevilPath, art = art, controller = controller,
            tint = new Color(0.7f, 0.85f, 1f), worldSize = 0.75f, animationSpeed = 1.6f,
            auraColor = new Color(0.2f, 0.55f, 1f, 0.6f), framePrefix = "veloz_", fps = 14f
        };
        guardian ??= new Entry
        {
            label = "Diablillo perseguidor (cubito verde)", prefabPath = GuardianPath, art = art, controller = controller,
            tint = new Color(0.75f, 1f, 0.75f), worldSize = 1.05f, animationSpeed = 0.8f,
            auraColor = new Color(0.25f, 0.95f, 0.3f, 0.6f), framePrefix = "perseguidor_", fps = 8f
        };
        LoadFrames(fast);
        LoadFrames(guardian);
        // Con dibujos propios: sin tinte, más grandes y con aura suave.
        if (fast.frames.Length > 0) { fast.tint = Color.white; fast.worldSize = 0.9f; fast.auraColor.a = 0.4f; }
        if (guardian.frames.Length > 0) { guardian.tint = Color.white; guardian.worldSize = 1.05f; guardian.auraColor.a = 0.4f; }
    }

    private static void LoadFrames(Entry e)
    {
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite " + e.framePrefix, new[] { DrawnFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!System.IO.Path.GetFileName(path).StartsWith(e.framePrefix)) continue;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) list.Add(sprite);
        }
        list.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));
        e.frames = list.ToArray();
        e.useDrawn = e.frames.Length > 0;
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Arrastra el PSB o PNG de cada personaje. Si no hay arte propio, deja el Diablo y cambia el color.\n" +
            "\"Ángulo\" corrige hacia dónde mira el dibujo (-90 si mira hacia arriba, 0 si mira a la derecha).",
            MessageType.Info);
        DrawEntry(fast);
        EditorGUILayout.Space();
        DrawEntry(guardian);
        EditorGUILayout.Space();
        if (GUILayout.Button("Aplicar a los dos prefabs", GUILayout.Height(32)))
        {
            Apply(fast);
            Apply(guardian);
            AssetDatabase.SaveAssets();
            Debug.Log("Arte de enemigos aplicado a FastDevil y GuardianDevil.");
        }
    }

    private static void DrawEntry(Entry e)
    {
        EditorGUILayout.LabelField(e.label, EditorStyles.boldLabel);
        if (e.frames != null && e.frames.Length > 0)
        {
            e.useDrawn = EditorGUILayout.Toggle($"Usar dibujo nuevo ({e.frames.Length} cuadros)", e.useDrawn);
            if (e.useDrawn)
            {
                e.fps = EditorGUILayout.Slider("Cuadros por segundo", e.fps, 1f, 24f);
                e.tint = EditorGUILayout.ColorField("Color", e.tint);
                e.worldSize = EditorGUILayout.Slider("Tamaño en el mundo", e.worldSize, 0.3f, 3f);
                e.angleOffset = EditorGUILayout.FloatField("Ángulo", e.angleOffset);
                e.aura = EditorGUILayout.Toggle("Aura de color", e.aura);
                if (e.aura) e.auraColor = EditorGUILayout.ColorField("Color del aura", e.auraColor);
                return;
            }
        }
        e.art = (GameObject)EditorGUILayout.ObjectField("Arte (PSB/PNG)", e.art, typeof(GameObject), false);
        if (e.art == null)
        {
            Sprite sprite = (Sprite)EditorGUILayout.ObjectField("…o un Sprite", null, typeof(Sprite), false);
            if (sprite != null) e.art = SpriteToTempArt(sprite);
        }
        e.controller = (RuntimeAnimatorController)EditorGUILayout.ObjectField(
            "Animator Controller", e.controller, typeof(RuntimeAnimatorController), false);
        e.tint = EditorGUILayout.ColorField("Color", e.tint);
        e.worldSize = EditorGUILayout.Slider("Tamaño en el mundo", e.worldSize, 0.3f, 3f);
        e.angleOffset = EditorGUILayout.FloatField("Ángulo", e.angleOffset);
        e.animationSpeed = EditorGUILayout.Slider("Velocidad de animación", e.animationSpeed, 0.2f, 3f);
        e.aura = EditorGUILayout.Toggle("Aura de color", e.aura);
        if (e.aura) e.auraColor = EditorGUILayout.ColorField("Color del aura", e.auraColor);
    }

    // Un PNG suelto no es un GameObject: lo envolvemos en un prefab sencillo.
    private static GameObject SpriteToTempArt(Sprite sprite)
    {
        string path = $"Assets/CantuGaming/Prefabs/Arte_{sprite.name}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        GameObject go = new GameObject(sprite.name);
        go.AddComponent<SpriteRenderer>().sprite = sprite;
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        DestroyImmediate(go);
        return saved;
    }

    private static void Apply(Entry e)
    {
        bool drawn = e.useDrawn && e.frames != null && e.frames.Length > 0;
        if (!drawn && e.art == null)
        {
            Debug.LogWarning($"{e.label}: no hay arte asignado, se omite.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(e.prefabPath);
        try
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                Debug.LogError($"{e.prefabPath} no tiene un hijo \"Visual\".");
                return;
            }

            // El cubito de colores queda apagado (no borrado) por si hay que volver atrás.
            SpriteRenderer placeholder = visual.GetComponent<SpriteRenderer>();
            if (placeholder != null) placeholder.enabled = false;

            Transform old = visual.Find(ArtChildName);
            if (old != null) DestroyImmediate(old.gameObject);

            Transform pivot = new GameObject(ArtChildName).transform;
            pivot.SetParent(visual, false);

            GameObject instance;
            if (drawn)
            {
                instance = new GameObject("Dibujo");
                instance.transform.SetParent(pivot, false);
                SpriteRenderer drawnRenderer = instance.AddComponent<SpriteRenderer>();
                drawnRenderer.sortingOrder = 0;
                instance.AddComponent<SpriteFrameAnimator2D>().Setup(e.frames, e.fps);
            }
            else
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(e.art, pivot);
                if (instance == null) instance = Instantiate(e.art, pivot);
            }
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            if (!drawn && e.controller != null)
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = e.controller;
                animator.speed = e.animationSpeed;
            }

            foreach (SpriteRenderer r in instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                r.color = e.tint;
                r.sortingOrder += 10;
            }

            FitAndCenter(pivot, visual, e.worldSize);
            SetAngleOffset(root, e.angleOffset);
            SetImpactColors(root, e.aura ? e.auraColor : e.tint);
            SetAura(root, e);

            PrefabUtility.SaveAsPrefabAsset(root, e.prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void FitAndCenter(Transform pivot, Transform visual, float worldSize)
    {
        if (!TryGetBounds(pivot, out Bounds bounds)) return;

        float biggest = Mathf.Max(bounds.size.x, bounds.size.y);
        if (biggest > 0.0001f) pivot.localScale = Vector3.one * (worldSize / biggest);

        if (!TryGetBounds(pivot, out bounds)) return;
        Vector3 shift = visual.position - bounds.center;
        shift.z = 0f;
        pivot.position += shift;
    }

    private static bool TryGetBounds(Transform t, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    private static void SetAngleOffset(GameObject root, float angle)
    {
        EnemyChase2D chase = root.GetComponent<EnemyChase2D>();
        if (chase != null)
        {
            SerializedObject so = new SerializedObject(chase);
            so.FindProperty("ajusteDeAngulo").floatValue = angle;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GuardianDevilPatrol2D patrol = root.GetComponent<GuardianDevilPatrol2D>();
        if (patrol != null)
        {
            SerializedObject so = new SerializedObject(patrol);
            so.FindProperty("visualAngleOffset").floatValue = angle;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void SetAura(GameObject root, Entry e)
    {
        EnemyAura2D aura = root.GetComponent<EnemyAura2D>();
        if (!e.aura)
        {
            if (aura != null) DestroyImmediate(aura, true);
            return;
        }
        if (aura == null) aura = root.AddComponent<EnemyAura2D>();
        SerializedObject so = new SerializedObject(aura);
        so.FindProperty("color").colorValue = e.auraColor;
        so.FindProperty("worldRadius").floatValue = e.worldSize * 0.6f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetImpactColors(GameObject root, Color tint)
    {
        ImpactParticleColors2D colors = root.GetComponent<ImpactParticleColors2D>();
        if (colors == null) return;
        SerializedObject so = new SerializedObject(colors);
        SerializedProperty list = so.FindProperty("colors");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(0).colorValue = tint;
        list.GetArrayElementAtIndex(1).colorValue = Color.Lerp(tint, Color.white, 0.4f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
