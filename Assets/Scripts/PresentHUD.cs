using TMPro;
using UnityEngine;

public class PresentHUD : MonoBehaviour
{
    [Header("UI Reference")]
    public TMP_Text statusText;

    private void Update()
    {
        if (statusText == null) return;

        if (PresentTracker.Instance == null)
        {
            statusText.text = "Placed: 0/0   |   Stolen: 0   |   Recovered: 0";
            return;
        }

        int placed = PresentTracker.Instance.PlacedCount;
        int stolen = PresentTracker.Instance.StolenCount;
        int recovered = PresentTracker.Instance.RecoveredCount;
        int total = PresentTracker.Instance.TotalSpots;

        statusText.text = $"Placed: {placed}/{total}   |   Stolen: {stolen}   |   Recovered: {recovered}";
    }
}