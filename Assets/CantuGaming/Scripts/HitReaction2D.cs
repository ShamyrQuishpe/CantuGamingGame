using UnityEngine;


[DisallowMultipleComponent]
public class HitReaction2D : MonoBehaviour
{
    private const float FlashDuration = 0.3f;
    private const float PunchDuration = 0.28f;

    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private Transform punchTarget;
    private Vector3 punchBaseScale;
    private Color flashColor;
    private float flashTime;
    private float punchTime;
    private float punchStrength;

    public static void Play(Component who, Color color, float strength = 1f)
    {
        if (who == null) return;
        HitReaction2D reaction = who.GetComponent<HitReaction2D>();
        if (reaction == null) reaction = who.gameObject.AddComponent<HitReaction2D>();
        reaction.Trigger(color, strength);
    }

    
    public static void ImpactWave(Vector2 a, Vector2 b, Color color, float size = 1f)
    {
        ImpactWave2D.Spawn((a + b) * 0.5f, color, size);
        CameraFollow2D.Shake(0.12f * size, 0.18f);
    }

    private void Awake()
    {
        CacheRenderers();

        
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.transform != transform) punchTarget = animator.transform.parent != transform
            ? animator.transform.parent : animator.transform;
        else if (transform.childCount > 0) punchTarget = transform.GetChild(0);
        if (punchTarget != null) punchBaseScale = punchTarget.localScale;
    }

    private void CacheRenderers()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
    }

    private void Trigger(Color color, float strength)
    {
        
        if (flashTime > 0f) ApplyFlash(0f);
        else CacheRenderers();

        flashColor = color;
        flashTime = FlashDuration;
        punchTime = PunchDuration;
        punchStrength = Mathf.Clamp(strength, 0.2f, 2f);
    }

    private void Update()
    {
        if (flashTime > 0f)
        {
            flashTime = Mathf.Max(0f, flashTime - Time.deltaTime);
            float t = flashTime / FlashDuration;
            float blink = Mathf.Abs(Mathf.Sin((1f - t) * Mathf.PI * 2.5f));
            ApplyFlash(t * blink);
        }

        if (punchTarget != null && punchTime > 0f)
        {
            punchTime = Mathf.Max(0f, punchTime - Time.deltaTime);
            float p = 1f - punchTime / PunchDuration;
            float wave = Mathf.Sin(p * Mathf.PI * 3f) * (1f - p) * 0.35f * punchStrength;
            punchTarget.localScale = new Vector3(
                punchBaseScale.x * (1f + wave),
                punchBaseScale.y * (1f - wave),
                punchBaseScale.z);
            if (punchTime == 0f) punchTarget.localScale = punchBaseScale;
        }
    }

    private void ApplyFlash(float amount)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Color target = new Color(flashColor.r, flashColor.g, flashColor.b, baseColors[i].a);
            renderers[i].color = Color.Lerp(baseColors[i], target, amount);
        }
    }

    private void OnDisable()
    {
        if (flashTime > 0f) ApplyFlash(0f);
        flashTime = 0f;
        if (punchTarget != null) punchTarget.localScale = punchBaseScale;
        punchTime = 0f;
    }
}
