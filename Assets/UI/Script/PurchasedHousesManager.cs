using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Tracks which houses the player has bought, persists across scenes
/// and across sessions (PlayerPrefs + JSON). Put this on a GameObject
/// in your very first/boot scene.
/// </summary>
public class PurchasedHousesManager : MonoBehaviour
{
    public static PurchasedHousesManager Instance { get; private set; }

    private const string SaveKey = "PurchasedHouseIds";

    private List<string> _purchasedHouseIds = new List<string>();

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

    public bool IsPurchased(HouseData house) => _purchasedHouseIds.Contains(house.houseId);

    public void MarkPurchased(HouseData house)
    {
        if (IsPurchased(house)) return;
        _purchasedHouseIds.Add(house.houseId);
        Save();
    }

    // Call this when the player sells the house, if you want it to
    // become purchasable again (or just leave it owned forever).
    public void RemovePurchase(HouseData house)
    {
        _purchasedHouseIds.Remove(house.houseId);
        Save();
    }

    public IReadOnlyList<string> PurchasedIds => _purchasedHouseIds;

    private void Save()
    {
        var wrapper = new IdListWrapper { ids = _purchasedHouseIds.ToArray() };
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    private void Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return;
        var json = PlayerPrefs.GetString(SaveKey);
        var wrapper = JsonUtility.FromJson<IdListWrapper>(json);
        _purchasedHouseIds = wrapper?.ids?.ToList() ?? new List<string>();
    }

    [System.Serializable]
    private class IdListWrapper
    {
        public string[] ids;
    }
}