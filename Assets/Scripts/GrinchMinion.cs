using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GrinchMinion : MonoBehaviour
{
    [Header("Movement & Theft")]
    public float moveSpeed = 2.5f;
    public float stealRadius = 0.6f;
    public Transform stolenPresentVisual;

    [Header("Santa Hit Reaction")]
    public int maxHits = 2;
    public float knockbackForce = 6f;
    public float stunDuration = 0.4f;

    [Header("Respawn")]
    public bool respawnAfterDefeat = true;
    public float respawnDelay = 4f;

    private Rigidbody2D rb;
    private PresentSpot targetSpot;
    private Vector3 spawnPosition;
    private Coroutine activeRespawnRoutine;
    private bool hasStolenPresent;
    private int currentHits;
    private float stunTimer;
    private bool isDefeated;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spawnPosition = transform.position;
        ResetMinionState();
    }

    private void OnEnable()
    {
        if (isDefeated && activeRespawnRoutine == null)
        {
            activeRespawnRoutine = StartCoroutine(RespawnRoutine());
        }
    }

    private void OnDisable()
    {
        if (activeRespawnRoutine != null)
        {
            StopCoroutine(activeRespawnRoutine);
            activeRespawnRoutine = null;
        }
    }

    private void FixedUpdate()
    {
        if (isDefeated || !gameObject.activeInHierarchy) return;

        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            return;
        }

        if (!hasStolenPresent)
        {
            if (targetSpot == null || !targetSpot.HasPresent)
            {
                targetSpot = FindNearestPlacedSpot();
            }

            if (targetSpot != null)
            {
                Vector2 toSpot = targetSpot.transform.position - transform.position;
                if (toSpot.magnitude <= stealRadius)
                {
                    StealFromSpot(targetSpot);
                }
                else
                {
                    rb.linearVelocity = toSpot.normalized * moveSpeed;
                }
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            Vector2 escapeDir = targetSpot != null
                ? ((Vector2)transform.position - (Vector2)targetSpot.transform.position).normalized
                : Vector2.up;
            rb.linearVelocity = escapeDir * moveSpeed;
        }
    }

    public void HitBySanta(Vector2 hitDirection)
    {
        if (isDefeated) return;

        currentHits++;
        stunTimer = stunDuration;
        rb.linearVelocity = Vector2.zero;

        if (hitDirection.sqrMagnitude > 0.0001f)
        {
            rb.AddForce(hitDirection.normalized * knockbackForce, ForceMode2D.Impulse);
        }

        if (currentHits >= maxHits)
        {
            if (hasStolenPresent && targetSpot != null)
            {
                targetSpot.PlacePresent();
                if (PresentTracker.Instance != null)
                {
                    PresentTracker.Instance.RegisterPresentRecovered();
                }
            }

            if (respawnAfterDefeat)
            {
                if (activeRespawnRoutine != null)
                {
                    StopCoroutine(activeRespawnRoutine);
                }
                activeRespawnRoutine = StartCoroutine(DefeatAndRespawnRoutine());
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator DefeatAndRespawnRoutine()
    {
        isDefeated = true;
        rb.linearVelocity = Vector2.zero;
        SetVisualsAndCollidersEnabled(false);

        yield return new WaitForSeconds(respawnDelay);

        FinishRespawn();
    }

    private IEnumerator RespawnRoutine()
    {
        isDefeated = true;
        SetVisualsAndCollidersEnabled(false);

        yield return new WaitForSeconds(respawnDelay);

        FinishRespawn();
    }

    private void FinishRespawn()
    {
        transform.position = spawnPosition;
        ResetMinionState();
        SetVisualsAndCollidersEnabled(true);
        isDefeated = false;
        activeRespawnRoutine = null;
    }

    private void ResetMinionState()
    {
        currentHits = 0;
        stunTimer = 0f;
        hasStolenPresent = false;
        targetSpot = null;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (stolenPresentVisual != null)
        {
            stolenPresentVisual.gameObject.SetActive(false);
        }
    }

    private void SetVisualsAndCollidersEnabled(bool enabled)
    {
        foreach (Renderer rend in GetComponentsInChildren<Renderer>(true))
        {
            if (rend.transform == stolenPresentVisual) continue;
            rend.enabled = enabled;
        }

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
        {
            col.enabled = enabled;
        }
    }

    private PresentSpot FindNearestPlacedSpot()
    {
        PresentSpot[] spots = FindObjectsByType<PresentSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        PresentSpot best = null;
        float bestDist = float.MaxValue;

        foreach (PresentSpot spot in spots)
        {
            if (!spot.HasPresent || spot.assignedPresent == null) continue;
            float dist = Vector2.Distance(transform.position, spot.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = spot;
            }
        }

        return best;
    }

    private void StealFromSpot(PresentSpot spot)
    {
        spot.ClearPlacedPresent();
        hasStolenPresent = true;
        rb.linearVelocity = Vector2.zero;

        if (stolenPresentVisual != null)
        {
            stolenPresentVisual.gameObject.SetActive(true);
        }

        if (PresentTracker.Instance != null)
        {
            PresentTracker.Instance.RegisterPresentStolen();
        }
    }
}