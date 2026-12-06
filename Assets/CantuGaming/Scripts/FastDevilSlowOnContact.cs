using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyChase2D))]
public class FastDevilSlowOnContact : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float slowdownPercent = 0.25f;
    [SerializeField, Min(0f)] private float slowdownDuration = 2f;
    [SerializeField, Min(0f)] private float hitCooldown = 5f;
    [SerializeField] private Color hitColor = new Color(0.3f, 0.6f, 1f);

    private float nextHitTime;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryHit(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHit(other);
    }

    private void TryHit(Collider2D other)
    {
        if (!isActiveAndEnabled || other == null || Time.time < nextHitTime) return;

        SquareMover player = other.GetComponentInParent<SquareMover>();
        if (player == null) return;

        nextHitTime = Time.time + hitCooldown;
        HitReaction2D.ImpactWave(transform.position, player.transform.position, hitColor, 1f);
        HitReaction2D.Play(this, Color.white, 0.8f);
        PlayerShield2D shield = player.GetComponent<PlayerShield2D>();
        if (shield != null && shield.TryAbsorbHit()) return;

        HitReaction2D.Play(player, hitColor, 1f);
        player.ApplyTemporarySlowdown(1f - slowdownPercent, slowdownDuration);
    }
}
