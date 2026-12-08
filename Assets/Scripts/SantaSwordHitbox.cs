using System.Collections.Generic;
using UnityEngine;

public class SantaSwordHitbox : MonoBehaviour
{
    [Header("Swing Area")]
    public float attackRange = 1.2f;
    public Vector2 boxSize = new Vector2(1.2f, 1.0f);
    public float hitCooldown = 0.2f;

    [Header("Input (Optional if Called From Another Script)")]
    public bool listenForAttackKey = true;
    public KeyCode attackKey = KeyCode.Mouse0;

    private Vector2 facingDir = Vector2.right;
    private float nextAttackTime;

    private void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 moveInput = new Vector2(h, v);
        if (moveInput.sqrMagnitude > 0.001f)
        {
            facingDir = moveInput.normalized;
        }

        if (listenForAttackKey && Time.time >= nextAttackTime && Input.GetKeyDown(attackKey))
        {
            nextAttackTime = Time.time + hitCooldown;
            TriggerSwing();
        }
    }

    public void TriggerSwing()
    {
        Vector2 origin = (Vector2)transform.position + facingDir * (attackRange * 0.5f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(origin, boxSize, 0f);
        HashSet<GrinchMinion> hitMinions = new HashSet<GrinchMinion>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            GrinchMinion grinch = hit.GetComponentInParent<GrinchMinion>();
            if (grinch == null || hitMinions.Contains(grinch)) continue;

            hitMinions.Add(grinch);
            Vector2 knockDir = (Vector2)(grinch.transform.position - transform.position);
            if (knockDir.sqrMagnitude < 0.0001f)
            {
                knockDir = facingDir;
            }

            grinch.HitBySanta(knockDir);
            Debug.Log($"SantaSwordHitbox hit {grinch.name}", grinch);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 dir = Application.isPlaying ? facingDir : Vector2.right;
        Vector2 origin = (Vector2)transform.position + dir * (attackRange * 0.5f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(origin, boxSize);
    }
}
