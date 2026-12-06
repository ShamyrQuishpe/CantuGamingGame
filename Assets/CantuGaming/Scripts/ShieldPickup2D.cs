using UnityEngine;


[DisallowMultipleComponent]
public class ShieldPickup2D : MonoBehaviour
{
    private const float SpawnDuration = 0.45f;
    private const float CollectDuration = 0.4f;
    private const float BaseScale = 0.5f;

    [SerializeField, Min(0f)] private float bobHeight = 0.22f;
    [SerializeField, Min(0f)] private float bobSpeed = 2.4f;
    [SerializeField] private float spinSpeed = 120f;
    [SerializeField] private Color glowColor = new Color(0.6f, 0.95f, 1f);

    private ShieldPickupSpawner spawner;
    private PlayerShield2D playerShield;
    private CollectionBurst2D collectionBurst;
    private BoxCollider2D pickupCollider;

    private Transform visual;
    private Transform cube;
    private Transform halo;
    private SpriteRenderer face;
    private SpriteRenderer border;
    private SpriteRenderer haloRenderer;
    private SpriteRenderer shadow;
    private Transform[] glints;
    private SpriteRenderer[] glintRenderers;

    private float age;
    private float collectTime;
    private bool collected;

    private void Awake()
    {
        
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        shadow = CreateSquare("Sombra", visual, new Color(0f, 0f, 0f, 0.25f), 10);
        shadow.transform.localPosition = new Vector3(0f, -0.28f, 0f);

        haloRenderer = CreateSquare("Halo", visual, glowColor, 11);
        halo = haloRenderer.transform;

        cube = new GameObject("Cubo").transform;
        cube.SetParent(visual, false);
        border = CreateSquare("Borde gris", cube, new Color(0.45f, 0.48f, 0.52f), 12);
        border.transform.localScale = Vector3.one * 1.18f;
        face = CreateSquare("Cara", cube, Color.white, 13);

        glints = new Transform[4];
        glintRenderers = new SpriteRenderer[glints.Length];
        for (int i = 0; i < glints.Length; i++)
        {
            glintRenderers[i] = CreateSquare("Destello", visual, Color.white, 14);
            glints[i] = glintRenderers[i].transform;
            glints[i].localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        pickupCollider = gameObject.AddComponent<BoxCollider2D>();
        pickupCollider.isTrigger = true;
        pickupCollider.size = Vector2.one * 0.8f;

        UpdateVisual();
    }

    private static SpriteRenderer CreateSquare(string name, Transform parent, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = ShieldPrimitiveSprite.Square;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    public void Initialize(ShieldPickupSpawner owner, PlayerShield2D shield, CollectionBurst2D burst)
    {
        spawner = owner;
        playerShield = shield;
        collectionBurst = burst;
    }

    private void Update()
    {
        if (collected)
        {
            collectTime += Time.deltaTime;
            float p = Mathf.Clamp01(collectTime / CollectDuration);
            visual.localScale = Vector3.one * BaseScale * Mathf.Lerp(1f, 3.5f, p);
            SetAlpha(1f - p);
            if (p >= 1f) Destroy(gameObject);
            return;
        }

        age += Time.deltaTime;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        
        float s = Mathf.Clamp01(age / SpawnDuration);
        float c1 = 1.70158f, c3 = c1 + 1f;
        float pop = s >= 1f ? 1f : 1f + c3 * Mathf.Pow(s - 1f, 3f) + c1 * Mathf.Pow(s - 1f, 2f);
        visual.localScale = Vector3.one * BaseScale * Mathf.Max(0f, pop);

        
        float bob = Mathf.Sin(age * bobSpeed) * bobHeight;
        cube.localPosition = new Vector3(0f, bob / BaseScale, 0f);
        cube.localRotation = Quaternion.Euler(0f, 0f, age * spinSpeed);
        cube.localScale = Vector3.one * (1f + Mathf.Sin(age * bobSpeed * 2f) * 0.12f);

        
        float shadowSize = 1f - (bob / Mathf.Max(0.001f, bobHeight)) * 0.15f;
        shadow.transform.localScale = new Vector3(0.9f * shadowSize, 0.25f * shadowSize, 1f);

        
        float pulse = 0.5f + 0.5f * Mathf.Sin(age * 3.2f);
        halo.localPosition = cube.localPosition;
        halo.localRotation = Quaternion.Euler(0f, 0f, -age * spinSpeed);
        halo.localScale = Vector3.one * Mathf.Lerp(1.8f, 2.8f, pulse);
        haloRenderer.color = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Lerp(0.35f, 0.75f, pulse));

        
        for (int i = 0; i < glints.Length; i++)
        {
            float angle = age * 1.6f + i * Mathf.PI * 0.5f;
            glints[i].localPosition = cube.localPosition + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 1.7f;
            float twinkle = Mathf.Max(0f, Mathf.Sin(age * 5f + i * 1.7f));
            glints[i].localScale = Vector3.one * (0.2f + 0.25f * twinkle);
            glintRenderers[i].color = new Color(1f, 1f, 1f, twinkle);
        }
    }

    private void SetAlpha(float alpha)
    {
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            Color color = r.color;
            color.a = Mathf.Min(color.a, alpha);
            r.color = color;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other == null) return;
        PlayerShield2D shield = other.GetComponentInParent<PlayerShield2D>();
        if (shield == null || shield != playerShield || !shield.TryActivate()) return;

        collected = true;
        pickupCollider.enabled = false;
        for (int i = 0; i < glintRenderers.Length; i++) glintRenderers[i].enabled = false;
        CollectionBurst2D.Spawn(collectionBurst, transform.position, Color.white);
        HitReaction2D.Play(shield, glowColor, 0.7f);
        spawner?.PickupCollected(this);
    }
}
