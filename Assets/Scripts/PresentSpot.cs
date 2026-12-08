using UnityEngine;

public class PresentSpot : MonoBehaviour
{
    [Header("Spot Settings")]
    public SpriteRenderer highlightRenderer;
    public Transform holdProgressVisual; // Optional child circle/ring that scales while holding E
    public Transform assignedPresent;
    public float holdDuration = 1.0f;

    [Header("Placement Safeguards")]
    [Tooltip("Prevents other scripts or animations from zeroing out or disabling the present after placement.")]
    public bool lockPresentAfterPlacement = true;
    public Vector3 placedScale = Vector3.one;

    public bool HasPresent { get; private set; }
    private bool santaInRange;
    private float holdTimer;
    private Vector3 progressFullScale = Vector3.one;

    private void Awake()
    {
        if (holdProgressVisual != null)
        {
            progressFullScale = holdProgressVisual.localScale;
            holdProgressVisual.localScale = Vector3.zero;
            holdProgressVisual.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (assignedPresent != null)
        {
            assignedPresent.gameObject.SetActive(false);
        }
        SetPlacedState(false);

        if (PresentTracker.Instance != null)
        {
            PresentTracker.Instance.RegisterSpot(this);
        }

        Debug.Log($"Start ran on {gameObject.name}");
    }

    private void Update()
    {
        if (HasPresent || !santaInRange)
        {
            ResetHoldProgress();
            return;
        }

        if (Input.GetKey(KeyCode.E))
        {
            holdTimer += Time.deltaTime;
            UpdateHoldProgressVisual();

            if (holdTimer >= holdDuration)
            {
                PlacePresent();
            }
        }
        else
        {
            ResetHoldProgress();
        }
    }

    private void LateUpdate()
    {
        if (HasPresent && lockPresentAfterPlacement && assignedPresent != null)
        {
            if (!assignedPresent.gameObject.activeSelf)
            {
                assignedPresent.gameObject.SetActive(true);
            }
            if (assignedPresent.localScale != placedScale)
            {
                assignedPresent.localScale = placedScale;
            }
        }
    }

    public void PlacePresent()
    {
        ResetHoldProgress();
        SetPlacedState(true);

        if (assignedPresent != null)
        {
            assignedPresent.position = transform.position;
            assignedPresent.localScale = placedScale;
            assignedPresent.gameObject.SetActive(true);
            Debug.Log($"Placed {assignedPresent.name} at {assignedPresent.position}", assignedPresent);
        }

        if (PresentTracker.Instance != null)
        {
            PresentTracker.Instance.NotifyPresentPlaced(this);
        }
    }

    public void ClearPlacedPresent()
    {
        SetPlacedState(false);
        if (assignedPresent != null)
        {
            assignedPresent.gameObject.SetActive(false);
        }
    }

    private void UpdateHoldProgressVisual()
    {
        if (holdProgressVisual == null) return;
        if (!holdProgressVisual.gameObject.activeSelf)
        {
            holdProgressVisual.gameObject.SetActive(true);
        }

        float t = Mathf.Clamp01(holdTimer / Mathf.Max(0.01f, holdDuration));
        holdProgressVisual.localScale = progressFullScale * t;
    }

    private void ResetHoldProgress()
    {
        holdTimer = 0f;
        if (holdProgressVisual != null)
        {
            holdProgressVisual.localScale = Vector3.zero;
            holdProgressVisual.gameObject.SetActive(false);
        }
    }

    private void SetPlacedState(bool placed)
    {
        HasPresent = placed;
        if (highlightRenderer != null)
        {
            highlightRenderer.enabled = !placed;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"Trigger entered by: {other.name} Tag: {other.tag} on {gameObject.name}");
        if (other.CompareTag("Player"))
        {
            santaInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            santaInRange = false;
            ResetHoldProgress();
        }
    }
}