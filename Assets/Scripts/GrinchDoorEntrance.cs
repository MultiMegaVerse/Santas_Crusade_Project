using System.Collections;
using UnityEngine;

public class GrinchDoorEntrance : MonoBehaviour
{
[Header("Door & Steal Path")]
public Transform doorSpawnPoint;
public Transform entryTargetPoint;
public float moveSpeed = 3.0f;
public float arrivalThreshold = 0.08f;
public float stealPauseDuration = 0.5f;
public bool disableObjectOnExit = true;

[Header("Optional Components to Pause During Sequence")]
public Behaviour[] scriptsToDisableWhileBusy;
public Animator animator;
public string walkBoolName = "";

public bool IsEnteringFromDoor { get; private set; }
public bool IsBusy { get; private set; }

private Coroutine activeRoutine;
private Rigidbody2D rb2d;
private RigidbodyType2D savedBodyType;
private bool hasSavedRb;

private void Awake()
{
rb2d = GetComponent<Rigidbody2D>();
}

public void BeginEntrance()
{
StartSequence(null, exitAfterSteal: false);
}

public void BeginStealAndExit(PresentSpot targetSpot)
{
StartSequence(targetSpot, exitAfterSteal: true);
}

private void StartSequence(PresentSpot targetSpot, bool exitAfterSteal)
{
if (IsBusy) return;

gameObject.SetActive(true);
if (activeRoutine != null)
{
StopCoroutine(activeRoutine);
}

activeRoutine = StartCoroutine(SequenceRoutine(targetSpot, exitAfterSteal));
}

private IEnumerator SequenceRoutine(PresentSpot targetSpot, bool exitAfterSteal)
{
IsBusy = true;
IsEnteringFromDoor = true;
SetScriptsEnabled(false);
LockPhysicsForSequence(true);

if (doorSpawnPoint != null)
{
transform.position = doorSpawnPoint.position;
}

SetWalking(true);

if (entryTargetPoint != null)
{
yield return StartCoroutine(MoveToPoint(entryTargetPoint.position));
}

IsEnteringFromDoor = false;

if (exitAfterSteal && targetSpot != null && targetSpot.HasPresent)
{
yield return StartCoroutine(MoveToPoint(targetSpot.transform.position));

if (targetSpot.HasPresent)
{
SetWalking(false);
yield return new WaitForSeconds(stealPauseDuration);

targetSpot.ClearPlacedPresent();
if (PresentTracker.Instance != null)
{
PresentTracker.Instance.RegisterPresentStolen(targetSpot);
}
SetWalking(true);
}

if (doorSpawnPoint != null)
{
yield return StartCoroutine(MoveToPoint(doorSpawnPoint.position));
}

FinishSequence(disableOnExit: disableObjectOnExit);
yield break;
}

FinishSequence(disableOnExit: false);
}

private void FinishSequence(bool disableOnExit)
{
SetWalking(false);
LockPhysicsForSequence(false);
SetScriptsEnabled(true);
IsEnteringFromDoor = false;
IsBusy = false;
activeRoutine = null;

if (disableOnExit)
{
gameObject.SetActive(false);
}
}

private IEnumerator MoveToPoint(Vector2 target)
{
float startZ = transform.position.z;

while (Vector2.Distance(transform.position, target) > arrivalThreshold)
{
Vector2 current = transform.position;
Vector2 nextPos = Vector2.MoveTowards(current, target, moveSpeed * Time.deltaTime);

float dx = nextPos.x - current.x;
if (Mathf.Abs(dx) > 0.001f)
{
Vector3 scale = transform.localScale;
scale.x = Mathf.Abs(scale.x) * (dx > 0 ? 1f : -1f);
transform.localScale = scale;
}

transform.position = new Vector3(nextPos.x, nextPos.y, startZ);
yield return null;
}

transform.position = new Vector3(target.x, target.y, startZ);
}

private void LockPhysicsForSequence(bool lockPhysics)
{
if (rb2d == null)
{
rb2d = GetComponent<Rigidbody2D>();
}

if (rb2d == null) return;

if (lockPhysics)
{
if (!hasSavedRb)
{
savedBodyType = rb2d.bodyType;
hasSavedRb = true;
}

rb2d.linearVelocity = Vector2.zero;
rb2d.angularVelocity = 0f;
rb2d.bodyType = RigidbodyType2D.Kinematic;
}
else if (hasSavedRb)
{
rb2d.linearVelocity = Vector2.zero;
rb2d.angularVelocity = 0f;
rb2d.bodyType = savedBodyType;
}
}

private void SetWalking(bool walking)
{
if (animator != null && !string.IsNullOrEmpty(walkBoolName))
{
animator.SetBool(walkBoolName, walking);
}
}

private void SetScriptsEnabled(bool enabledState)
{
if (scriptsToDisableWhileBusy == null) return;

foreach (Behaviour script in scriptsToDisableWhileBusy)
{
if (script != null)
{
script.enabled = enabledState;
}
}
}
}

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