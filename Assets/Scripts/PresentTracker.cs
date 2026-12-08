using UnityEngine;

public class PresentTracker : MonoBehaviour
{
    public static PresentTracker Instance { get; private set; }

    public int PlacedCount { get; private set; }
    public int StolenCount { get; private set; }
    public int RecoveredCount { get; private set; }
    public int TotalSpots { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        RefreshSpotCounts();
    }

    private void Update()
    {
        RefreshSpotCounts();
    }

    public void RegisterPresentStolen()
    {
        StolenCount++;
        RefreshSpotCounts();
    }

    public void RegisterPresentRecovered()
    {
        RecoveredCount++;
        RefreshSpotCounts();
    }

    public void RefreshSpotCounts()
    {
        PresentSpot[] spots = FindObjectsByType<PresentSpot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        TotalSpots = spots.Length;

        int placed = 0;
        foreach (PresentSpot spot in spots)
        {
            if (spot != null && spot.HasPresent)
            {
                placed++;
            }
        }

        PlacedCount = placed;
    }
}