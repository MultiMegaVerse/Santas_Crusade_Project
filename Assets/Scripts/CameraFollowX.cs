using UnityEngine;

public class CameraFollowX : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 10f;

    private float fixedY;
    private float fixedZ;

    void Start()
    {
        fixedY = transform.position.y;
        fixedZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float desiredX = target.position.x;
        float smoothedX = Mathf.Lerp(transform.position.x, desiredX, smoothSpeed * Time.deltaTime);

        transform.position = new Vector3(smoothedX, fixedY, fixedZ);
    }
}