using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SquareMover))]
public class PlayerImpactParticles2D : MonoBehaviour
{
    [SerializeField] private CollectionBurst2D burstPrefab;
    [SerializeField, Min(0f)] private float cooldown = 0.3f;
    [SerializeField, Min(0f)] private float minimumImpactSpeed = 0.5f;
    [SerializeField] private Color[] dustColors;
    [SerializeField] private Color[] enemyColors;

    private PlayerShield2D shield;
    private float nextBurstTime;
    private int shieldConsumedFrame = -1;
    private bool pending;
    private bool pendingEnemy;
    private int pendingFrame;
    private Vector2 pendingPoint;
    private Vector2 pendingNormal;
    private Color[] pendingColors;

    private void Awake()
    {
        shield = GetComponent<PlayerShield2D>();
    }

    private void OnEnable()
    {
        if (shield != null) shield.ShieldConsumed += OnShieldConsumed;
    }

    private void OnDisable()
    {
        if (shield != null) shield.ShieldConsumed -= OnShieldConsumed;
        pending = false;
    }

    private void OnShieldConsumed()
    {
        shieldConsumedFrame = Time.frameCount;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isActiveAndEnabled || pending || burstPrefab == null || collision.collider == null ||
            collision.collider.isTrigger || collision.contactCount == 0 ||
            collision.relativeVelocity.sqrMagnitude < minimumImpactSpeed * minimumImpactSpeed ||
            Time.unscaledTime < nextBurstTime) return;

        Collider2D other = collision.collider;
        pendingEnemy = other.GetComponentInParent<EnemyChase2D>() != null ||
            other.GetComponentInParent<GuardianDevilPatrol2D>() != null;
        ImpactParticleColors2D overrideColors = other.GetComponentInParent<ImpactParticleColors2D>();
        pendingColors = overrideColors != null && overrideColors.Colors != null && overrideColors.Colors.Length > 0
            ? overrideColors.Colors : pendingEnemy ? enemyColors : dustColors;

        ContactPoint2D contact = collision.GetContact(0);
        pendingPoint = contact.point;
        pendingNormal = contact.normal;
        Vector2 awayFromSurface = (Vector2)transform.position - pendingPoint;
        if (Vector2.Dot(pendingNormal, awayFromSurface) < 0f) pendingNormal = -pendingNormal;
        if (pendingNormal.sqrMagnitude < 0.0001f)
            pendingNormal = awayFromSurface.sqrMagnitude > 0.0001f ? awayFromSurface.normalized : Vector2.up;

        pendingFrame = Time.frameCount;
        pending = true;
    }

    private void LateUpdate()
    {
        if (!pending) return;
        pending = false;
        if (pendingEnemy && shieldConsumedFrame == pendingFrame) return;

        CollectionBurst2D.SpawnImpact(burstPrefab, pendingPoint, pendingNormal, pendingColors);
        nextBurstTime = Time.unscaledTime + cooldown;
    }
}
