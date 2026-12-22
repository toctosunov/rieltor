using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which houses the player has bought, and the Layout Seed used
/// to generate each one (TЗ 8.1 / 10), so re-entering a purchased house
/// regenerates the exact same floor plan instead of a new random one.
/// The data itself lives in SaveSystem (save.json); this component just keeps
/// the same API the shop UI already uses. Put it on a GameObject in your
/// very first/boot scene.
/// </summary>
public class PurchasedHousesManager : MonoBehaviour
{
    public static PurchasedHousesManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool IsPurchased(HouseData house) => SaveSystem.FindHouse(house.houseId) != null;

    public void MarkPurchased(HouseData house)
    {
        if (IsPurchased(house)) return;

        SaveSystem.Data.houses.Add(new HousePurchaseRecord
        {
            houseId = house.houseId,
            layoutSeed = Random.Range(int.MinValue, int.MaxValue)
        });

        // Written right away together with the money that was just spent.
        SaveSystem.Save();
    }

    /// <summary>
    /// The seed to feed into RoomAssembler for this house. If the house
    /// hasn't been purchased yet (e.g. testing a scene directly in the
    /// editor), this returns a fresh seed without persisting it.
    /// </summary>
    public int GetSeed(HouseData house)
    {
        var record = SaveSystem.FindHouse(house.houseId);
        return record != null ? record.layoutSeed : Random.Range(int.MinValue, int.MaxValue);
    }

    public void RemovePurchase(HouseData house)
    {
        SaveSystem.Data.houses.RemoveAll(r => r.houseId == house.houseId);
        SaveSystem.Save();
    }

    public IReadOnlyList<HousePurchaseRecord> Records => SaveSystem.Data.houses;
}
