using UnityEngine;

public class CameraFollowX : MonoBehaviour
{
    [Header("Target & Smoothing")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 10f;

    [Header("Horizontal Bounds")]
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private bool autoAdjustForCameraWidth = true;

    private Camera cam;
    private float fixedY;
    private float fixedZ;
    private bool initialized;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            cam = Camera.main;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (!initialized)
        {
            fixedY = transform.position.y;
            fixedZ = transform.position.z;
            initialized = true;
        }

        float effectiveMinX = minX;
        float effectiveMaxX = maxX;

        if (autoAdjustForCameraWidth && cam != null && cam.orthographic)
        {
            float halfWidth = cam.orthographicSize * cam.aspect;
            if (maxX - minX > halfWidth * 2f)
            {
                effectiveMinX = minX + halfWidth;
                effectiveMaxX = maxX - halfWidth;
            }
            else
            {
                float centerX = (minX + maxX) * 0.5f;
                effectiveMinX = centerX;
                effectiveMaxX = centerX;
            }
        }

        float clampedTargetX = Mathf.Clamp(target.position.x, effectiveMinX, effectiveMaxX);
        float smoothedX = Mathf.Lerp(transform.position.x, clampedTargetX, smoothSpeed * Time.deltaTime);

        transform.position = new Vector3(smoothedX, fixedY, fixedZ);
    }
}