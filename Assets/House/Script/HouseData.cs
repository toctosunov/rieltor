using UnityEngine;

/// <summary>
/// ScriptableObject describing one purchasable/sellable house.
/// Create instances via: right-click in Project window -> Create -> RealtorGame -> House Data
/// </summary>
[CreateAssetMenu(fileName = "NewHouse", menuName = "RealtorGame/House Data")]
public class HouseData : ScriptableObject
{
    [Header("Identity")]
    public string houseId;          // unique id, e.g. "house_suburban_01"
    public string displayName;      // "Old Suburban House"
    [TextArea] public string description;
    public Sprite thumbnail;        // shown in the 2D selection menu

    [Header("Economy")]
    public int purchasePrice;       // what it costs the player to take on this job
    public int baseSellValue;       // value before any cleaning/renovation is applied
    public int maxPossibleValue;    // value if fully cleaned, exorcised and renovated

    [Header("Scene / Generation")]
    public string sceneToLoad;              // name of the 3D scene to load (or a shared "HouseInterior" scene)
    public RoomModuleSet[] possibleRooms;   // pools of room prefabs this house can randomly draw from
    public int roomCount = 4;               // how many rooms to assemble for this house

    [Header("Content")]
    public int minGhosts;
    public int maxGhosts;
    public int minDirtLevel;   // 0-100, used to scale cleaning task count
    public int maxDirtLevel;

    public bool isUnlocked;    // whether it currently shows up as purchasable
}

/// <summary>
/// A pool of interchangeable room prefabs for one "slot" in the house
/// (e.g. all possible kitchens, all possible bedrooms).
/// </summary>
[System.Serializable]
public class RoomModuleSet
{
    public string roomType;       // "Kitchen", "Bedroom", "Basement", etc.
    public GameObject[] prefabVariants;
}