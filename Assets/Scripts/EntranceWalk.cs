using UnityEngine;

public class EntranceWalk : MonoBehaviour
{
    [Header("Entrance Settings")]
    [SerializeField] private Vector3 startOffset = new Vector3(0f, 2.5f, 0f);
    [SerializeField] private float walkDuration = 1.5f;

    [Header("Handoff References")]
    [SerializeField] private MonoBehaviour movementScript;
    [SerializeField] private Behaviour attackScript;
    [SerializeField] private Behaviour cameraFollowScript;

    private Vector3 startPos;
    private Vector3 targetPos;
    private float elapsed;
    private bool isWalking = true;

    private void Awake()
    {
        // Santa is placed at his starting spot in the scene; walk toward startPos + startOffset
        startPos = transform.position;
        targetPos = startPos + startOffset;

        if (movementScript != null) movementScript.enabled = false;
        if (attackScript != null) attackScript.enabled = false;
        if (cameraFollowScript != null) cameraFollowScript.enabled = false;
    }

    private void Update()
    {
        if (!isWalking) return;

        elapsed += Time.deltaTime;
        float t = walkDuration > 0f ? Mathf.Clamp01(elapsed / walkDuration) : 1f;
        transform.position = Vector3.Lerp(startPos, targetPos, t);

        if (t >= 1f || Vector3.Distance(transform.position, targetPos) <= 0.001f)
        {
            FinishEntrance();
        }
    }

    private void FinishEntrance()
    {
        if (!isWalking) return;

        isWalking = false;
        transform.position = targetPos;

        if (movementScript != null) movementScript.enabled = true;
        if (attackScript != null) attackScript.enabled = true;
        if (cameraFollowScript != null) cameraFollowScript.enabled = true;

        enabled = false;
    }
}