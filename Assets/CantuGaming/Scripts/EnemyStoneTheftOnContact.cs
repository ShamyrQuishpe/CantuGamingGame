using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyStoneTheftOnContact : MonoBehaviour
{
    [SerializeField] private StoneFollowAnchor stone;
    [SerializeField] private Transform playerAnchor;
    [SerializeField] private Transform enemyAnchor;

    private readonly HashSet<Collider2D> playerContacts = new HashSet<Collider2D>();
    private bool transferredDuringContact;

    public bool IsPlayerHoldingStone => stone != null && playerAnchor != null && stone.Anchor == playerAnchor;
    public bool IsEnemyHoldingStone => stone != null && enemyAnchor != null && stone.Anchor == enemyAnchor;

    private void OnCollisionEnter2D(Collision2D collision) { TryTransferOnContact(collision.collider); }
    private void OnCollisionStay2D(Collision2D collision) { TryTransferOnContact(collision.collider); }
    private void OnCollisionExit2D(Collision2D collision) { EndContact(collision.collider); }
    private void OnTriggerEnter2D(Collider2D other) { TryTransferOnContact(other); }
    private void OnTriggerStay2D(Collider2D other) { TryTransferOnContact(other); }
    private void OnTriggerExit2D(Collider2D other) { EndContact(other); }

    private void TryTransferOnContact(Collider2D other)
    {
        if (!isActiveAndEnabled || other == null) return;
        SquareMover player = other.GetComponentInParent<SquareMover>();
        if (player == null) return;
        playerContacts.Add(other);
        if (transferredDuringContact || stone == null || playerAnchor == null || enemyAnchor == null) return;

        
        PlayerShield2D shield = player.GetComponent<PlayerShield2D>();
        if (stone.Anchor == playerAnchor && shield != null && shield.TryAbsorbHit())
        {
            transferredDuringContact = true;
            HitReaction2D.ImpactWave(transform.position, player.transform.position, new Color(0.6f, 0.95f, 1f), 1.2f);
            HitReaction2D.Play(this, Color.white, 1f);
            return;
        }

        
        bool stolen = stone.TryTransfer(playerAnchor, enemyAnchor);
        bool recovered = !stolen && stone.TryTransfer(enemyAnchor, playerAnchor);
        if (!stolen && !recovered) return;

        transferredDuringContact = true;
        Color color = stolen ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.85f, 0.3f);
        HitReaction2D.ImpactWave(transform.position, player.transform.position, color, 1.4f);
        HitReaction2D.Play(stolen ? (Component)player : this, color, 1.3f);
        HitReaction2D.Play(stolen ? (Component)this : player, Color.white, 0.6f);
    }

    private void EndContact(Collider2D other)
    {
        playerContacts.Remove(other);
        if (playerContacts.Count == 0) transferredDuringContact = false;
    }

    private void OnDisable()
    {
        playerContacts.Clear();
        transferredDuringContact = false;
    }
}
