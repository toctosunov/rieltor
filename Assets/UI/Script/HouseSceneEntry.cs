using UnityEngine;

/// <summary>
/// Entry point for the 3D house scene. Reads which house was bought
/// (GameSession.SelectedHouse), gets its persisted Layout Seed, assembles
/// the floor plan + furniture/dirt/ghosts via RoomAssembler, and drops the
/// player inside the entry room.
/// </summary>
public class HouseSceneEntry : MonoBehaviour
{
    [Header("Where generated rooms are parented")]
    public Transform roomsParent;

    [Header("Grid layout")]
    [Tooltip("Must match the footprint (width/depth) your room prefabs are built to, so adjacent rooms line up.")]
    public float cellSize = 7.4f;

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

        // Locked + hidden cursor for third-person play (Esc releases it).
        if (FindFirstObjectByType<CursorLocker>() == null)
            new GameObject("CursorLocker").AddComponent<CursorLocker>();

        var record = SteamHouse.Guest?null:SaveSystem.FindHouse(house.houseId);
        int seed = record != null
            ? record.layoutSeed
            : Random.Range(int.MinValue, int.MaxValue);

        seed=SteamHouse.Layout(seed);
        SteamHouse.Enter(house.houseId,seed);
        var result = RoomAssembler.Assemble(house, roomsParent, Mathf.Min(cellSize,7.4f), seed);

        if (!result.success)
            Debug.LogWarning("HouseSceneEntry: house layout generation did not fully succeed - the house may be incomplete. See earlier warnings/errors.");

        HouseRuntimeState.CurrentHouseCondition = result.conditionTracker;

        var player = SpawnPlayer(result.entryRoom);
        EnsurePlayerComponents(player);
        if(player) player.AddComponent<Workshop>();
        EnsureProgressHud();
    }

    GameObject SpawnPlayer(GameObject entryRoom)
    {
        if (entryRoom == null)
        {
            Debug.LogWarning("HouseSceneEntry: no entry room was generated, cannot position player.");
            return existingPlayer != null ? existingPlayer.gameObject : null;
        }

        var spawnPoint = FindSpawnPoint(entryRoom);
        Vector3 pos = spawnPoint != null ? spawnPoint.position : entryRoom.transform.position;
        Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        if (existingPlayer != null)
        {
            existingPlayer.position = pos;
            existingPlayer.rotation = rot;
            return existingPlayer.gameObject;
        }

        if (playerPrefab != null)
            return Instantiate(playerPrefab, pos, rot);

        Debug.LogWarning("HouseSceneEntry: no existingPlayer or playerPrefab assigned.");
        return null;
    }

    // PlayerInput (Send Messages) only delivers OnClean to components on its own
    // GameObject, so the interactor has to live on the player root. PlayerFear
    // is the target ghosts try to scare.
    void EnsurePlayerComponents(GameObject player)
    {
        if (player == null) return;

        if (player.GetComponent<PlayerInteractor>() == null)
            player.AddComponent<PlayerInteractor>();

        if (player.GetComponent<PlayerFear>() == null)
            player.AddComponent<PlayerFear>();
    }

    // Builds a minimal "Уборка / Призраки" readout if the scene has no ProgressHUD.
    void EnsureProgressHud()
    {
        if (FindFirstObjectByType<ProgressHUD>() != null) return;

        var text = RuntimeHud.CreateText(
            "ProgressText",
            anchor: new Vector2(0f, 1f),
            pivot: new Vector2(0f, 1f),
            anchoredPosition: new Vector2(30f, -30f),
            size: new Vector2(1100f, 70f),
            alignment: TMPro.TextAlignmentOptions.TopLeft,
            fontSize: 36f);

        var hud = text.gameObject.AddComponent<ProgressHUD>();
        hud.progressText = text;
    }

    Transform FindSpawnPoint(GameObject room)
    {
        foreach (Transform child in room.GetComponentsInChildren<Transform>())
            if (child.CompareTag("PlayerSpawn"))
                return child;
        return null;
    }
}
