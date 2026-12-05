using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyChase2D))]
public class FastDevilSlowOnContact : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float slowdownPercent = 0.25f;
    [SerializeField, Min(0f)] private float slowdownDuration = 2f;
    [SerializeField, Min(0f)] private float hitCooldown = 5f;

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
        PlayerShield2D shield = player.GetComponent<PlayerShield2D>();
        if (shield != null && shield.TryAbsorbHit()) return;

        player.ApplyTemporarySlowdown(1f - slowdownPercent, slowdownDuration);
    }
}
