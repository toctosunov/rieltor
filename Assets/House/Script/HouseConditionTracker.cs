using System;
using UnityEngine;

/// <summary>
/// Tracks one house instance's cleaning/exorcism progress (TЗ section 7).
/// Created fresh per house visit by HouseContentSpawner; DirtSpot and
/// Ghost report into it as they get cleaned/banished. Later, the selling
/// system reads CleanlinessPercent / GhostClearPercent to compute the
/// sale price.
/// </summary>
public class HouseConditionTracker : MonoBehaviour
{
    public int TotalDirtSpots { get; private set; }
    public int CleanedDirtSpots { get; private set; }
    public int TotalGhosts { get; private set; }
    public int ExorcisedGhosts { get; private set; }

    public float CleanlinessPercent => TotalDirtSpots == 0 ? 100f : (CleanedDirtSpots / (float)TotalDirtSpots) * 100f;
    public float GhostClearPercent => TotalGhosts == 0 ? 100f : (ExorcisedGhosts / (float)TotalGhosts) * 100f;
    public bool IsFullyDone => CleanedDirtSpots >= TotalDirtSpots && ExorcisedGhosts >= TotalGhosts;

    public event Action OnProgressChanged;

    public void RegisterDirt() => TotalDirtSpots++;
    public void RegisterGhost() => TotalGhosts++;

    public void ReportDirtCleaned()
    {
        CleanedDirtSpots++;
        OnProgressChanged?.Invoke();
    }

    public void ReportGhostExorcised()
    {
        ExorcisedGhosts++;
        OnProgressChanged?.Invoke();
    }
}
