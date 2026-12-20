using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which houses the player has bought, and the Layout Seed used
/// to generate each one (TЗ 8.1 / 10), so re-entering a purchased house
/// regenerates the exact same floor plan instead of a new random one.
/// Persists via PlayerPrefs + JSON. Put this on a GameObject in your
/// very first/boot scene.
/// </summary>
public class PurchasedHousesManager : MonoBehaviour
{
    public static PurchasedHousesManager Instance { get; private set; }

    private const string SaveKey = "PurchasedHouses";

    private List<HousePurchaseRecord> _records = new List<HousePurchaseRecord>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public bool IsPurchased(HouseData house) => FindRecord(house.houseId) != null;

    public void MarkPurchased(HouseData house)
    {
        if (IsPurchased(house)) return;

        var record = new HousePurchaseRecord
        {
            houseId = house.houseId,
            layoutSeed = Random.Range(int.MinValue, int.MaxValue)
        };
        _records.Add(record);
        Save();
    }

    /// <summary>
    /// The seed to feed into RoomAssembler for this house. If the house
    /// hasn't been purchased yet (e.g. testing a scene directly in the
    /// editor), this returns a fresh seed without persisting it.
    /// </summary>
    public int GetSeed(HouseData house)
    {
        var record = FindRecord(house.houseId);
        return record != null ? record.layoutSeed : Random.Range(int.MinValue, int.MaxValue);
    }

    public void RemovePurchase(HouseData house)
    {
        _records.RemoveAll(r => r.houseId == house.houseId);
        Save();
    }

    public IReadOnlyList<HousePurchaseRecord> Records => _records;

    private HousePurchaseRecord FindRecord(string houseId) => _records.Find(r => r.houseId == houseId);

    private void Save()
    {
        var wrapper = new SaveWrapper { records = _records };
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    private void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        var json = PlayerPrefs.GetString(SaveKey);
        var wrapper = JsonUtility.FromJson<SaveWrapper>(json);
        _records = wrapper?.records ?? new List<HousePurchaseRecord>();
    }

    [System.Serializable]
    private class SaveWrapper
    {
        public List<HousePurchaseRecord> records;
    }
}

[System.Serializable]
public class HousePurchaseRecord
{
    public string houseId;
    public int layoutSeed;
}
