using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class PresentTracker : MonoBehaviour
{
    public static PresentTracker Instance { get; private set; }

    [Header("Grinch Entrance & Steal Loop")]
    [SerializeField] private GrinchMinion grinchMinion;
    [SerializeField] private int presentsNeededToEnter = 1;
    [SerializeField] private float recoverTimeLimit = 10.0f;
    [SerializeField] private float delayAfterLostBeforeNextRun = 1.5f;

    [Header("Win Condition & Credits Transition")]
    [SerializeField] private int targetPresentCount = 30;
    [SerializeField] private float creditsLoadDelay = 0.0f;
#if UNITY_EDITOR
    [SerializeField] private SceneAsset creditsSceneAsset;
#endif
    [SerializeField] private string creditsSceneName = "credits";

    public int PlacedCount { get; private set; }
    public int StolenCount { get; private set; }
    public int RecoveredCount { get; private set; }
    public int LostCount { get; private set; }
    public int TotalSpots { get; private set; }
    public bool HasWonGame { get; private set; }
    public bool IsTransitioningToCredits { get; private set; }

    public event Action OnGameWon;
    public event Action<PresentSpot> OnPresentBecameLost;

    private readonly List<PendingStolenPresent> pendingStolen = new List<PendingStolenPresent>();
    private readonly List<PresentSpot> allSpots = new List<PresentSpot>();
    private bool hasTriggeredInitialEntrance;
    private bool awaitingNextStealAfterLost;
    private float nextAllowedStealTime;

    private struct PendingStolenPresent
    {
        public PresentSpot Spot;
        public float Deadline;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (creditsSceneAsset != null)
        {
            creditsSceneName = creditsSceneAsset.name;
        }
    }
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CollectSceneSpots();
        RefreshCounts();
    }

    private void Start()
    {
        CollectSceneSpots();
        RefreshCounts();
        CheckWinCondition();
    }

    private void Update()
    {
        if (HasWonGame || IsTransitioningToCredits)
        {
            return;
        }

        RefreshCounts();
        UpdatePendingStolenDeadlines();
        CheckWinCondition();
    }

    private void CollectSceneSpots()
    {
        PresentSpot[] found = FindObjectsByType<PresentSpot>(FindObjectsSortMode.None);
        for (int i = 0; i < found.Length; i++)
        {
            PresentSpot spot = found[i];
            if (spot != null && !allSpots.Contains(spot))
            {
                allSpots.Add(spot);
            }
        }
    }

    private void CheckWinCondition()
    {
        if (HasWonGame || IsTransitioningToCredits)
        {
            return;
        }

        if (targetPresentCount > 0 && PlacedCount >= targetPresentCount)
        {
            HasWonGame = true;
            OnGameWon?.Invoke();
            StartCoroutine(LoadCreditsRoutine());
        }
    }

    private IEnumerator LoadCreditsRoutine()
    {
        IsTransitioningToCredits = true;

        if (creditsLoadDelay > 0f)
        {
            yield return new WaitForSeconds(creditsLoadDelay);
        }

        if (!string.IsNullOrWhiteSpace(creditsSceneName))
        {
            SceneManager.LoadScene(creditsSceneName);
        }
        else
        {
            Debug.LogWarning("PresentTracker: creditsSceneName is empty. Drag a scene into Credits Scene Asset or set the scene name.");
        }
    }

    private void UpdatePendingStolenDeadlines()
    {
        if (pendingStolen.Count == 0)
        {
            return;
        }

        float now = Time.time;
        for (int i = pendingStolen.Count - 1; i >= 0; i--)
        {
            PendingStolenPresent entry = pendingStolen[i];
            if (now >= entry.Deadline)
            {
                pendingStolen.RemoveAt(i);
                LostCount++;
                awaitingNextStealAfterLost = true;
                nextAllowedStealTime = now + delayAfterLostBeforeNextRun;
                OnPresentBecameLost?.Invoke(entry.Spot);
            }
        }
    }

    public void RegisterSpot(PresentSpot spot)
    {
        if (spot != null && !allSpots.Contains(spot))
        {
            allSpots.Add(spot);
            RefreshCounts();
        }
    }

    public void NotifyPresentPlaced(PresentSpot spot)
    {
        if (spot != null && !allSpots.Contains(spot))
        {
            allSpots.Add(spot);
        }

        RefreshCounts();

        if (HasWonGame || IsTransitioningToCredits)
        {
            return;
        }

        if (targetPresentCount > 0 && PlacedCount >= targetPresentCount)
        {
            CheckWinCondition();
            return;
        }

        if (grinchMinion == null)
        {
            return;
        }

        if (!hasTriggeredInitialEntrance && PlacedCount >= presentsNeededToEnter)
        {
            hasTriggeredInitialEntrance = true;
            awaitingNextStealAfterLost = false;
            grinchMinion.StartStealRun(spot);
        }
        else if (awaitingNextStealAfterLost && Time.time >= nextAllowedStealTime)
        {
            awaitingNextStealAfterLost = false;
            grinchMinion.StartStealRun(spot);
        }
    }

    public void NotifyPresentStolen(PresentSpot spot)
    {
        StolenCount++;

        for (int i = pendingStolen.Count - 1; i >= 0; i--)
        {
            if (pendingStolen[i].Spot == spot)
            {
                pendingStolen.RemoveAt(i);
            }
        }

        pendingStolen.Add(new PendingStolenPresent
        {
            Spot = spot,
            Deadline = Time.time + recoverTimeLimit
        });

        RefreshCounts();
    }

    public void RegisterPresentStolen(PresentSpot spot)
    {
        NotifyPresentStolen(spot);
    }

    public void NotifyPresentRecovered(PresentSpot spot)
    {
        bool wasPending = false;
        for (int i = pendingStolen.Count - 1; i >= 0; i--)
        {
            if (pendingStolen[i].Spot == spot)
            {
                pendingStolen.RemoveAt(i);
                wasPending = true;
            }
        }

        if (wasPending)
        {
            RecoveredCount++;
        }

        RefreshCounts();
    }

    public void RegisterPresentRecovered(PresentSpot spot)
    {
        NotifyPresentRecovered(spot);
    }

    public void RefreshCounts()
    {
        if (allSpots.Count == 0)
        {
            CollectSceneSpots();
        }

        allSpots.RemoveAll(s => s == null);
        TotalSpots = allSpots.Count;

        int placed = 0;
        for (int i = 0; i < allSpots.Count; i++)
        {
            PresentSpot spot = allSpots[i];
            if (spot != null && spot.HasPresent)
            {
                placed++;
            }
        }

        PlacedCount = placed;
    }
}