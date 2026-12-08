using System.Collections;
using UnityEngine;

public class GrinchDoorEntrance : MonoBehaviour
{
    [Header("Door & Steal Path")]
    public Transform doorSpawnPoint;
    public Transform entryTargetPoint;
    public float moveSpeed = 3.0f;
    public float arrivalThreshold = 0.08f;
    public float stealPauseDuration = 0.5f;
    public bool disableObjectOnExit = true;

    [Header("Optional Components to Pause During Sequence")]
    public Behaviour[] scriptsToDisableWhileBusy;
    public Animator animator;
    public string walkBoolName = "";

    public bool IsEnteringFromDoor { get; private set; }
    public bool IsBusy { get; private set; }

    private Coroutine activeRoutine;
    private Rigidbody2D rb2d;
    private RigidbodyType2D savedBodyType;
    private bool hasSavedRb;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
    }

    public void BeginEntrance()
    {
        StartSequence(null, exitAfterSteal: false);
    }

    public void BeginStealAndExit(PresentSpot targetSpot)
    {
        StartSequence(targetSpot, exitAfterSteal: true);
    }

    private void StartSequence(PresentSpot targetSpot, bool exitAfterSteal)
    {
        if (IsBusy) return;

        gameObject.SetActive(true);
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        activeRoutine = StartCoroutine(SequenceRoutine(targetSpot, exitAfterSteal));
    }

    private IEnumerator SequenceRoutine(PresentSpot targetSpot, bool exitAfterSteal)
    {
        IsBusy = true;
        IsEnteringFromDoor = true;
        SetScriptsEnabled(false);
        LockPhysicsForSequence(true);

        if (doorSpawnPoint != null)
        {
            transform.position = doorSpawnPoint.position;
        }

        SetWalking(true);

        if (entryTargetPoint != null)
        {
            yield return StartCoroutine(MoveToPoint(entryTargetPoint.position));
        }

        IsEnteringFromDoor = false;

        if (exitAfterSteal && targetSpot != null && targetSpot.HasPresent)
        {
            yield return StartCoroutine(MoveToPoint(targetSpot.transform.position));

            if (targetSpot.HasPresent)
            {
                SetWalking(false);
                yield return new WaitForSeconds(stealPauseDuration);

                targetSpot.ClearPlacedPresent();
                if (PresentTracker.Instance != null)
                {
                    PresentTracker.Instance.RegisterPresentStolen(targetSpot);
                }
                SetWalking(true);
            }

            if (doorSpawnPoint != null)
            {
                yield return StartCoroutine(MoveToPoint(doorSpawnPoint.position));
            }

            FinishSequence(disableOnExit: disableObjectOnExit);
            yield break;
        }

        FinishSequence(disableOnExit: false);
    }

    private void FinishSequence(bool disableOnExit)
    {
        SetWalking(false);
        LockPhysicsForSequence(false);
        SetScriptsEnabled(true);
        IsEnteringFromDoor = false;
        IsBusy = false;
        activeRoutine = null;

        if (disableOnExit)
        {
            gameObject.SetActive(false);
        }
    }

    private IEnumerator MoveToPoint(Vector2 target)
    {
        float startZ = transform.position.z;

        while (Vector2.Distance(transform.position, target) > arrivalThreshold)
        {
            Vector2 current = transform.position;
            Vector2 nextPos = Vector2.MoveTowards(current, target, moveSpeed * Time.deltaTime);

            float dx = nextPos.x - current.x;
            if (Mathf.Abs(dx) > 0.001f)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * (dx > 0 ? 1f : -1f);
                transform.localScale = scale;
            }

            transform.position = new Vector3(nextPos.x, nextPos.y, startZ);
            yield return null;
        }

        transform.position = new Vector3(target.x, target.y, startZ);
    }

    private void LockPhysicsForSequence(bool lockPhysics)
    {
        if (rb2d == null)
        {
            rb2d = GetComponent<Rigidbody2D>();
        }

        if (rb2d == null) return;

        if (lockPhysics)
        {
            if (!hasSavedRb)
            {
                savedBodyType = rb2d.bodyType;
                hasSavedRb = true;
            }

            rb2d.linearVelocity = Vector2.zero;
            rb2d.angularVelocity = 0f;
            rb2d.bodyType = RigidbodyType2D.Kinematic;
        }
        else if (hasSavedRb)
        {
            rb2d.linearVelocity = Vector2.zero;
            rb2d.angularVelocity = 0f;
            rb2d.bodyType = savedBodyType;
        }
    }

    private void SetWalking(bool walking)
    {
        if (animator != null && !string.IsNullOrEmpty(walkBoolName))
        {
            animator.SetBool(walkBoolName, walking);
        }
    }

    private void SetScriptsEnabled(bool enabledState)
    {
        if (scriptsToDisableWhileBusy == null) return;

        foreach (Behaviour script in scriptsToDisableWhileBusy)
        {
            if (script != null)
            {
                script.enabled = enabledState;
            }
        }
    }
}