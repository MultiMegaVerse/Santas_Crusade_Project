using TMPro;
using UnityEngine;

public class PresentHUD : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TMP_Text statusText;

    private void Update()
    {
        if (statusText == null)
        {
            return;
        }

        if (PresentTracker.Instance == null)
        {
            statusText.text = "Placed: 0/30 | Stolen: 0 | Recovered: 0 | Lost: 0";
            return;
        }

        PresentTracker tracker = PresentTracker.Instance;

        if (tracker.HasWonGame)
        {
            statusText.text = $"YOU WIN! All 30 filled | Lost: {tracker.LostCount}";
            return;
        }

        statusText.text = $"Placed: {tracker.PlacedCount}/30 | Stolen: {tracker.StolenCount} | Recovered: {tracker.RecoveredCount} | Lost: {tracker.LostCount}";
    }
}