using System.Collections;
using UnityEngine;

public class SantaSwordAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator anim;
    [SerializeField] private Collider2D swordHitbox;
    [SerializeField] private MonoBehaviour movementScript;

    [Header("Animator & Timing")]
    [SerializeField] private string attackTriggerName = "Attack";
    [SerializeField] private float swingStartDelay = 0.05f;
    [SerializeField] private float hitboxActiveTime = 0.18f;
    [SerializeField] private float attackCooldown = 0.35f;

    [Header("Hitbox & Movement")]
    [SerializeField] private float hitboxOffset = 0.45f;
    [SerializeField] private bool lockMovementDuringSwing = true;

    private Vector2 facingDir = Vector2.down;
    private float nextAttackTime;
    private bool isAttacking;

    private void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (swordHitbox != null) swordHitbox.enabled = false;
    }

    private void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        // Update facing direction toward the last movement input
        if (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f)
        {
            if (Mathf.Abs(x) >= Mathf.Abs(y))
                facingDir = new Vector2(Mathf.Sign(x), 0f);
            else
                facingDir = new Vector2(0f, Mathf.Sign(y));
        }

        // Left mouse button only
      if (!isAttacking && Time.time >= nextAttackTime && Input.GetMouseButtonDown(0))
        {
            StartCoroutine(SwingRoutine());
        }
    }

    private IEnumerator SwingRoutine()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        if (lockMovementDuringSwing && movementScript != null)
            movementScript.enabled = false;

        if (anim != null)
        {
            anim.SetBool("IsMoving", false);
            anim.SetFloat("MoveX", facingDir.x);
            anim.SetFloat("MoveY", facingDir.y);
            anim.SetTrigger(attackTriggerName);
        }

        if (swingStartDelay > 0f)
            yield return new WaitForSeconds(swingStartDelay);

        if (swordHitbox != null)
        {
            swordHitbox.transform.localPosition = (Vector3)(facingDir * hitboxOffset);
            swordHitbox.enabled = true;
        }

        yield return new WaitForSeconds(hitboxActiveTime);

        if (swordHitbox != null)
            swordHitbox.enabled = false;

        if (lockMovementDuringSwing && movementScript != null)
            movementScript.enabled = true;

        isAttacking = false;
    }
}