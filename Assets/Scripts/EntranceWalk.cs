using UnityEngine;

public class EntranceWalk : MonoBehaviour
{
    [Header("Entrance Walk Settings")]
    [SerializeField] private Vector2 walkDirection = new Vector2(0f, -1f);
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float walkDistance = 1.5f;

    [Header("Handoff References")]
    [SerializeField] private Behaviour movementScript;
    [SerializeField] private CameraFollowX cameraFollowScript;

    [Header("Animator Parameters")]
    [SerializeField] private string isMovingParam = "IsMoving";
    [SerializeField] private string moveXParam = "MoveX";
    [SerializeField] private string moveYParam = "MoveY";

    private Rigidbody2D rb;
    private Animator anim;

    private Vector2 startPos;
    private Vector2 finalPos;
    private bool isEntering = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        if (movementScript != null)
        {
            movementScript.enabled = false;
        }

        if (cameraFollowScript != null)
        {
            cameraFollowScript.enabled = false;
        }
    }

    private void Start()
    {
        Vector2 dir = walkDirection.sqrMagnitude > 0.0001f ? walkDirection.normalized : Vector2.down;
        walkDirection = dir;

        startPos = rb != null ? rb.position : (Vector2)transform.position;
        finalPos = startPos + walkDirection * walkDistance;
        isEntering = true;

        if (anim != null)
        {
            anim.SetBool(isMovingParam, true);
            anim.SetFloat(moveXParam, walkDirection.x);
            anim.SetFloat(moveYParam, walkDirection.y);
        }
    }

    private void FixedUpdate()
    {
        if (!isEntering)
        {
            return;
        }

        Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 step = walkDirection * (walkSpeed * Time.fixedDeltaTime);
        Vector2 nextPos = currentPos + step;

       float distanceMoved = Vector2.Distance(startPos, currentPos);
        if (distanceMoved >= walkDistance)
        {
        FinishEntrance();
        return;
        }

        if (rb != null)
        {
            rb.MovePosition(nextPos);
        }
        else
        {
            transform.position = nextPos;
        }
    }

    private void FinishEntrance()
    {
        Camera mainCam = Camera.main;
        Vector3 camPosBefore = mainCam != null ? mainCam.transform.position : Vector3.zero;
        Vector2 rbPosBeforeSnap = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 trPosBeforeSnap = transform.position;

        Debug.Log(
            $"[EntranceWalk End @ t={Time.time:F2}s] " +
            $"startPos={startPos}, finalPos={finalPos}, " +
            $"rbPosBefore={rbPosBeforeSnap}, trPosBefore={trPosBeforeSnap}, " +
            $"camPosBefore={camPosBefore}"
        );

        if (rb != null)
        {
            rb.MovePosition(finalPos);
            rb.position = finalPos;
        }
        else
        {
            transform.position = finalPos;
        }

        isEntering = false;

        if (anim != null)
        {
            anim.SetBool(isMovingParam, false);
            anim.SetFloat(moveXParam, walkDirection.x);
            anim.SetFloat(moveYParam, walkDirection.y);
        }

        if (movementScript != null)
        {
            movementScript.enabled = true;
        }

        if (cameraFollowScript != null)
        {
            cameraFollowScript.enabled = true;
        }

        Vector3 camPosAfter = mainCam != null ? mainCam.transform.position : Vector3.zero;

        Debug.Log(
            $"[EntranceWalk After Handoff] " +
            $"trPosAfter={transform.position}, camPosAfter={camPosAfter}, " +
            $"moveEnabled={movementScript?.enabled}, camFollowEnabled={cameraFollowScript?.enabled}"
        );

        enabled = false;
    }
}