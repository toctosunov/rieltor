using UnityEngine;

/// <summary>
/// Entry point for the 3D house scene. Reads which house was bought
/// (GameSession.SelectedHouse), gets its persisted Layout Seed, assembles
/// the floor plan + dirt/ghosts via RoomAssembler, and drops the player
/// inside the entry room.
/// </summary>
public class HouseSceneEntry : MonoBehaviour
{
    [Header("Where generated rooms are parented")]
    public Transform roomsParent;

    [Header("Grid layout")]
    [Tooltip("Must match the footprint (width/depth) your room prefabs are built to, so adjacent rooms line up.")]
    public float cellSize = 10f;

    [Header("Player")]
    public GameObject playerPrefab;     // used if no player already exists in the scene
    public Transform existingPlayer;    // or drag an already-placed player object here instead

    [Header("Fallback for testing in the editor without going through the shop")]
    public HouseData debugHouseOverride;

    void Start()
    {
        var house = GameSession.SelectedHouse != null ? GameSession.SelectedHouse : debugHouseOverride;

        if (house == null)
        {
            Debug.LogError("HouseSceneEntry: no HouseData set (GameSession.SelectedHouse is null and no debug override assigned).");
            return;
        }

        int seed = PurchasedHousesManager.Instance != null
            ? PurchasedHousesManager.Instance.GetSeed(house)
            : Random.Range(int.MinValue, int.MaxValue);

        var result = RoomAssembler.Assemble(house, roomsParent, cellSize, seed);

        if (!result.success)
            Debug.LogWarning("HouseSceneEntry: house layout generation did not fully succeed - the house may be incomplete. See earlier warnings/errors.");

        HouseRuntimeState.CurrentHouseCondition = result.conditionTracker;

        SpawnPlayer(result.entryRoom);
    }

    void SpawnPlayer(GameObject entryRoom)
    {
        if (entryRoom == null)
        {
            Debug.LogWarning("HouseSceneEntry: no entry room was generated, cannot position player.");
            return;
        }

        var spawnPoint = FindSpawnPoint(entryRoom);
        Vector3 pos = spawnPoint != null ? spawnPoint.position : entryRoom.transform.position;
        Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        if (existingPlayer != null)
        {
            existingPlayer.position = pos;
            existingPlayer.rotation = rot;
        }
        else if (playerPrefab != null)
        {
            Instantiate(playerPrefab, pos, rot);
        }
        else
        {
            Debug.LogWarning("HouseSceneEntry: no existingPlayer or playerPrefab assigned.");
        }
    }

    Transform FindSpawnPoint(GameObject room)
    {
        foreach (Transform child in room.GetComponentsInChildren<Transform>())
            if (child.CompareTag("PlayerSpawn"))
                return child;
        return null;
    }
}
