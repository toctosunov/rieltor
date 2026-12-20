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

    [Header("Scene")]
    public string sceneToLoad;      // name of the 3D scene to load (or a shared "HouseInterior" scene)

    [Header("Layout Rules (TЗ section 3.1)")]
    [Tooltip("Chance the Kitchen attaches directly to the Living Room instead of the hallway.")]
    [Range(0f, 1f)] public float kitchenAttachToLivingRoomChance = 0.5f;
    public bool includeBathroom = true;
    public int minBedrooms = 1;
    public int maxBedrooms = 3;

    [Header("Generation Safety (TЗ section 9)")]
    [Tooltip("How many times to retry generation with a new seed before giving up.")]
    public int maxGenerationAttempts = 5;

    [Header("Room Geometry (TЗ section 4, simplified to boxes for now)")]
    public float wallHeight = 3f;
    public float wallThickness = 0.2f;
    public float floorThickness = 0.2f;
    public float doorWidth = 1.2f;

    [Header("Content (TЗ section 7)")]
    [Tooltip("0-100. Rolled once per house visit, then converted into a number of dirt spots per room.")]
    public int minDirtLevel;
    public int maxDirtLevel;
    [Tooltip("How many dirt spots a room gets at dirtLevel = 100.")]
    public int maxDirtSpotsPerRoom = 5;
    public int minGhosts;
    public int maxGhosts;

    public bool isUnlocked;    // whether it currently shows up as purchasable
}
