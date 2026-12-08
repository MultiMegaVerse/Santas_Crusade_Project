using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GrinchMinion : MonoBehaviour
{
    [Header("Door & Movement")]
    public Transform doorSpawnPoint;
    public Transform entryPoint;
    public float moveSpeed = 2.5f;
    public float stealRadius = 0.6f;
    public float arrivalThreshold = 0.12f;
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
    private bool isEnteringFromDoor;
    private bool isActiveRun;
    private int currentHits;
    private float stunTimer;
    private bool isDefeated;

    public bool IsRunning => isActiveRun && !isDefeated;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spawnPosition = doorSpawnPoint != null ? doorSpawnPoint.position : transform.position;
        ResetMinionState();
    }

    private void OnEnable()
    {
        if (isDefeated && activeRespawnRoutine == null && respawnAfterDefeat)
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

    public void StartEntranceOnly()
    {
        if (isDefeated || !gameObject.activeInHierarchy) return;
        if (isActiveRun) return;

        isActiveRun = true;
        isEnteringFromDoor = entryPoint != null;
        hasStolenPresent = false;
        targetSpot = null;

        if (doorSpawnPoint != null)
        {
            transform.position = doorSpawnPoint.position;
        }
    }

    public void StartStealRun(PresentSpot spot)
    {
        if (isDefeated || spot == null || !spot.HasPresent) return;

        bool wasInactive = !gameObject.activeSelf;
        gameObject.SetActive(true);
        isActiveRun = true;
        hasStolenPresent = false;
        stunTimer = 0f;
        targetSpot = spot;

        Vector3 doorPos = doorSpawnPoint != null ? doorSpawnPoint.position : spawnPosition;
        if (wasInactive || Vector2.Distance(transform.position, doorPos) <= arrivalThreshold)
        {
            transform.position = doorPos;
            isEnteringFromDoor = entryPoint != null;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void FixedUpdate()
    {
        if (isDefeated || !gameObject.activeInHierarchy || rb == null) return;

        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            return;
        }

        if (!isActiveRun)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Step 1: Walk into the room from the door to entryPoint
        if (isEnteringFromDoor && entryPoint != null)
        {
            Vector2 toEntry = (Vector2)entryPoint.position - (Vector2)transform.position;
            if (toEntry.magnitude <= arrivalThreshold)
            {
                isEnteringFromDoor = false;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                MoveToward(entryPoint.position);
                return;
            }
        }

        // Step 2: Move to targetSpot and steal
        if (!hasStolenPresent)
        {
            if (targetSpot == null || !targetSpot.HasPresent)
            {
                targetSpot = FindNearestPlacedSpot();
            }

            if (targetSpot != null)
            {
                Vector2 toSpot = (Vector2)targetSpot.transform.position - (Vector2)transform.position;
                if (toSpot.magnitude <= stealRadius)
                {
                    StealFromSpot(targetSpot);
                }
                else
                {
                    MoveToward(targetSpot.transform.position);
                }
            }
            else
            {
                // No placed presents available right now: head back to door and exit
                hasStolenPresent = true;
            }
        }
        // Step 3: After stealing (or if no valid spot remains), walk back to the door and exit
        else
        {
            Vector3 exitPos = doorSpawnPoint != null ? doorSpawnPoint.position : spawnPosition;
            Vector2 toExit = (Vector2)exitPos - (Vector2)transform.position;

            if (toExit.magnitude <= arrivalThreshold)
            {
                rb.linearVelocity = Vector2.zero;
                isActiveRun = false;
                hasStolenPresent = false;
                targetSpot = null;

                if (stolenPresentVisual != null)
                {
                    stolenPresentVisual.gameObject.SetActive(false);
                }

                gameObject.SetActive(false);
            }
            else
            {
                MoveToward(exitPos);
            }
        }
    }

    private void MoveToward(Vector3 destination)
    {
        Vector2 dir = ((Vector2)destination - (Vector2)transform.position).normalized;
        rb.linearVelocity = dir * moveSpeed;

        if (Mathf.Abs(dir.x) > 0.01f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (dir.x > 0f ? 1f : -1f);
            transform.localScale = scale;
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
                    PresentTracker.Instance.RegisterPresentRecovered(targetSpot);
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
        isActiveRun = false;
        rb.linearVelocity = Vector2.zero;
        SetVisualsAndCollidersEnabled(false);

        yield return new WaitForSeconds(respawnDelay);

        FinishRespawn();
    }

    private IEnumerator RespawnRoutine()
    {
        isDefeated = true;
        isActiveRun = false;
        SetVisualsAndCollidersEnabled(false);

        yield return new WaitForSeconds(respawnDelay);

        FinishRespawn();
    }

    private void FinishRespawn()
    {
        transform.position = doorSpawnPoint != null ? doorSpawnPoint.position : spawnPosition;
        ResetMinionState();
        SetVisualsAndCollidersEnabled(true);
        isDefeated = false;
        activeRespawnRoutine = null;

        targetSpot = FindNearestPlacedSpot();
        if (targetSpot != null)
        {
            isEnteringFromDoor = entryPoint != null;
            isActiveRun = true;
        }
    }

    private void ResetMinionState()
    {
        currentHits = 0;
        stunTimer = 0f;
        hasStolenPresent = false;
        isEnteringFromDoor = false;
        isActiveRun = false;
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
        PresentSpot[] spots = FindObjectsByType<PresentSpot>(FindObjectsInactive.Exclude);
        PresentSpot best = null;
        float bestDist = float.MaxValue;

        foreach (PresentSpot spot in spots)
        {
            if (spot == null || !spot.HasPresent || spot.assignedPresent == null) continue;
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
            PresentTracker.Instance.RegisterPresentStolen(spot);
        }
    }
}