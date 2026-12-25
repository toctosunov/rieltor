using System;
using UnityEngine;

/// <summary>
/// Tracks one house instance's cleaning/exorcism progress (TЗ section 7).
/// Created fresh per house visit by HouseContentSpawner; DirtSpot and
/// Ghost report into it as they get cleaned/banished. Progress is also
/// written into the house's save record, so it survives leaving the house
/// and restarting the game. Later, the selling system reads
/// CleanlinessPercent / GhostClearPercent to compute the sale price.
/// </summary>
public class HouseConditionTracker : MonoBehaviour
{
    public int TotalDirtSpots { get; private set; }
    public int CleanedDirtSpots { get; private set; }
    public int TotalGhosts { get; private set; }
    public int ExorcisedGhosts { get; private set; }

    public float CleanlinessPercent => TotalDirtSpots == 0 ? 100f : (CleanedDirtSpots / (float)TotalDirtSpots) * 100f;
    public float GhostClearPercent => TotalGhosts == 0 ? 100f : (ExorcisedGhosts / (float)TotalGhosts) * 100f;
    public int RepairsRequired {get;private set;}
    public int RepairsDone {get;private set;}
    public void SetRepairs(int done,int total){
        RepairsRequired=total;RepairsDone=done;OnProgressChanged?.Invoke();
    }
    public bool IsFullyDone => RepairsDone>=RepairsRequired && CleanedDirtSpots >= TotalDirtSpots && ExorcisedGhosts >= TotalGhosts;

    public event Action OnProgressChanged;

    /// <summary>Save record of the house being visited (null when testing an unpurchased house).</summary>
    public HousePurchaseRecord Record { get; private set; }

    public void BindRecord(HousePurchaseRecord record) => Record = record;

    public bool IsDirtAlreadyCleaned(int index) => Record != null && Record.cleanedDirt.Contains(index);
    public bool IsGhostAlreadyExorcised(int index) => Record != null && Record.exorcisedGhosts.Contains(index);

    // alreadyDone = true counts something that was finished in an earlier visit.
    public void RegisterDirt(bool alreadyCleaned = false)
    {
        TotalDirtSpots++;
        if (alreadyCleaned) CleanedDirtSpots++;
    }

    public void RegisterGhost(bool alreadyExorcised = false)
    {
        TotalGhosts++;
        if (alreadyExorcised) ExorcisedGhosts++;
    }

    public void ReportDirtCleaned(int index = -1)
    {
        CleanedDirtSpots++;

        if (Record != null && index >= 0 && !Record.cleanedDirt.Contains(index))
        {
            Record.cleanedDirt.Add(index);
            SaveSystem.MarkDirty();
        }

        OnProgressChanged?.Invoke();
    }

    public void ReportGhostExorcised(int index = -1)
    {
        ExorcisedGhosts++;

        if (Record != null && index >= 0 && !Record.exorcisedGhosts.Contains(index))
        {
            Record.exorcisedGhosts.Add(index);
            SaveSystem.MarkDirty();
        }

        OnProgressChanged?.Invoke();
    }

    void OnDestroy()
    {
        // Leaving the house scene: make sure the latest progress is on disk.
        SaveSystem.SaveIfDirty();
    }
}
