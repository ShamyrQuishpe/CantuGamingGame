using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GuardianDevilPatrol2D))]
public class GuardianDevilKnockbackOnContact : MonoBehaviour
{
    [SerializeField, Min(0f)] private float knockbackIntensity = 6f;
    [SerializeField, Min(0f)] private float knockbackDuration = 0.15f;
    [SerializeField, Min(0f)] private float hitCooldown = 2f;
    [SerializeField] private Color hitColor = new Color(0.35f, 1f, 0.4f);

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
        HitReaction2D.ImpactWave(transform.position, player.transform.position, hitColor, 1.3f);
        HitReaction2D.Play(this, Color.white, 0.6f);
        PlayerShield2D shield = player.GetComponent<PlayerShield2D>();
        if (shield != null && shield.TryAbsorbHit()) return;

        HitReaction2D.Play(player, hitColor, 1.4f);

        Vector2 direction = (Vector2)player.transform.position - (Vector2)transform.position;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
        player.ApplyKnockback(direction, knockbackIntensity, knockbackDuration);
    }
}
