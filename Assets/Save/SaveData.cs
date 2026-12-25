using System;
using System.Collections.Generic;

/// <summary>
/// Everything that gets written to save.json. Plain serializable data only
/// (JsonUtility), so the file stays human-readable and Steam Cloud friendly.
/// Add new fields at the bottom and bump SaveSystem.CurrentVersion if old
/// saves need converting.
/// </summary>
[Serializable]
public class SaveData
{
    public int version = 1;
    public string savedAtUtc;

    public bool hasMoney;                 // false until the wallet has been touched (new game -> starting money)
    public int money;

    public int[] equipment;
    public List<HousePurchaseRecord> houses = new List<HousePurchaseRecord>();
}

/// <summary>
/// One purchased house: its layout seed (so the floor plan is identical every visit)
/// plus which dirt spots / ghosts have already been dealt with.
/// </summary>
[Serializable]
public class HousePurchaseRecord
{
    public string houseId;
    public int layoutSeed;

    // Fingerprint of the HouseData content settings the progress below belongs to.
    // If the designer changes dirt/ghost ranges, the old indices no longer match and are reset.
    public int contentHash;
    public int declinedOffers;
    public int[] catalogue;
    public bool[] dismantled;
    public int furnishingCost;
    public int[] finishes;
    public bool[] restored;
    public UnityEngine.Vector3[] furnishing;
    public float[] furnitureYaw;

    public List<int> cleanedDirt = new List<int>();        // spawn-order indices of cleaned dirt spots
    public List<int> exorcisedGhosts = new List<int>();    // spawn-order indices of banished ghosts
}
