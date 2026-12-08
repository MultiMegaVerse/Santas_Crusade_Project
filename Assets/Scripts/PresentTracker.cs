
using System;
using System.Collections.Generic;
using UnityEngine;

public class PresentTracker : MonoBehaviour
{
    public static PresentTracker Instance { get; private set; }

    [Header("Grinch Entrance & Steal Loop")]
    [SerializeField] private GrinchMinion grinchMinion;
    [SerializeField] private int presentsNeededToEnter = 1;
    [SerializeField] private float recoverTimeLimit = 10.0f;
    [SerializeField] private float delayAfterLostBeforeNextRun = 1.5f;

    [Header("Win Condition")]
    [SerializeField] private int targetPresentCount = 30;

    public int PlacedCount { get; private set; }
    public int StolenCount { get; private set; }
    public int RecoveredCount { get; private set; }
    public int LostCount { get; private set; }
    public int TotalSpots { get; private set; }
    public bool HasWonGame { get; private set; }

    public event Action OnGameWon;
    public event Action<PresentSpot> OnPresentBecameLost;

    private readonly List<PendingStolenPresent> pendingStolen = new List<PendingStolenPresent>();
    private PresentSpot lastTargetedSpot;
    private bool hasTriggeredInitialEntrance;
    private bool awaitingNextStealAfterLost;
    private float nextAllowedStealTime;

    private struct PendingStolenPresent
    {
        public PresentSpot Spot;
        public float Deadline;
    }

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
        if (HasWonGame) return;

        UpdatePendingStolenTimers();
        RefreshSpotCounts();
        CheckWinCondition();
        TryTriggerGrinchSteal();
    }

    private void UpdatePendingStolenTimers()
    {
        for (int i = pendingStolen.Count - 1; i >= 0; i--)
        {
            PendingStolenPresent item = pendingStolen[i];
            if (Time.time >= item.Deadline)
            {
                LostCount++;
                pendingStolen.RemoveAt(i);
                awaitingNextStealAfterLost = true;
                nextAllowedStealTime = Time.time + delayAfterLostBeforeNextRun;
                OnPresentBecameLost?.Invoke(item.Spot);
            }
        }
    }

    private void TryTriggerGrinchSteal()
    {
        if (!hasTriggeredInitialEntrance || grinchMinion == null) return;
        if (grinchMinion.IsRunning) return;
        if (!awaitingNextStealAfterLost) return;
        if (Time.time < nextAllowedStealTime) return;

        PresentSpot targetSpot = FindSpotWithPresent(preferDifferentFromLast: true);
        if (targetSpot == null) return;

        if (!grinchMinion.gameObject.activeInHierarchy)
        {
            grinchMinion.gameObject.SetActive(true);
            return;
        }

        awaitingNextStealAfterLost = false;
        lastTargetedSpot = targetSpot;
        nextAllowedStealTime = Time.time + delayAfterLostBeforeNextRun;
        grinchMinion.StartStealRun(targetSpot);
    }

    private PresentSpot FindSpotWithPresent(bool preferDifferentFromLast = false)
    {
        PresentSpot[] spots = FindObjectsByType<PresentSpot>(FindObjectsInactive.Exclude);

        List<PresentSpot> preferredSpots = new List<PresentSpot>();
        List<PresentSpot> fallbackSpots = new List<PresentSpot>();

        foreach (PresentSpot spot in spots)
        {
            if (spot == null || !spot.HasPresent || IsSpotAlreadyPending(spot))
            {
                continue;
            }

            fallbackSpots.Add(spot);

            if (!preferDifferentFromLast || spot != lastTargetedSpot)
            {
                preferredSpots.Add(spot);
            }
        }

        if (preferredSpots.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, preferredSpots.Count);
            return preferredSpots[idx];
        }

        if (fallbackSpots.Count > 0)
        {
            int idx = UnityEngine.Random.Range(0, fallbackSpots.Count);
            return fallbackSpots[idx];
        }

        return null;
    }

    private bool IsSpotAlreadyPending(PresentSpot spot)
    {
        for (int i = 0; i < pendingStolen.Count; i++)
        {
            if (pendingStolen[i].Spot == spot)
            {
                return true;
            }
        }
        return false;
    }

    public void RegisterPresentStolen(PresentSpot spot = null)
    {
        StolenCount++;
        pendingStolen.Add(new PendingStolenPresent
        {
            Spot = spot,
            Deadline = Time.time + recoverTimeLimit
        });
        RefreshSpotCounts();
    }

    public void RegisterPresentRecovered(PresentSpot spot = null)
    {
        RecoveredCount++;

        if (spot != null)
        {
            for (int i = pendingStolen.Count - 1; i >= 0; i--)
            {
                if (pendingStolen[i].Spot == spot)
                {
                    pendingStolen.RemoveAt(i);
                    break;
                }
            }
        }
        else if (pendingStolen.Count > 0)
        {
            pendingStolen.RemoveAt(0);
        }

        RefreshSpotCounts();
    }

    private void CheckWinCondition()
    {
        if (TotalSpots >= targetPresentCount && PlacedCount >= targetPresentCount)
        {
            HasWonGame = true;
            Debug.Log("You win! All 30 present spots are filled.");
            OnGameWon?.Invoke();
        }
    }

    public void RefreshSpotCounts()
    {
        PresentSpot[] spots = FindObjectsByType<PresentSpot>(FindObjectsInactive.Exclude);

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

        if (!hasTriggeredInitialEntrance && PlacedCount >= presentsNeededToEnter)
        {
            hasTriggeredInitialEntrance = true;
            awaitingNextStealAfterLost = false;
            nextAllowedStealTime = Time.time + delayAfterLostBeforeNextRun;

            if (grinchMinion != null)
            {
                PresentSpot firstSpot = FindSpotWithPresent(preferDifferentFromLast: false);
                if (firstSpot != null)
                {
                    lastTargetedSpot = firstSpot;
                    grinchMinion.gameObject.SetActive(true);
                    grinchMinion.StartStealRun(firstSpot);
                }
                else
                {
                    grinchMinion.gameObject.SetActive(true);
                    grinchMinion.StartEntranceOnly();
                }
            }
        }
    }
}