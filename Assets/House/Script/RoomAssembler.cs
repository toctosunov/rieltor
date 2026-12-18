using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a random floor plan out of a house's room-prefab pools.
///
/// Algorithm:
/// 1. Random-walk a set of grid cells (the floor plan's shape) starting
///    from (0,0), growing outward until `house.roomCount` cells exist.
/// 2. For each cell, work out which sides need a doorway, based on
///    which neighboring cells are also part of the layout.
/// 3. For each cell, pick a random room-type pool, then pick the
///    prefab variant from that pool whose doors are a superset of what
///    that cell needs (preferring the fewest unnecessary extra doors).
/// 4. Instantiate at grid position * cellSize.
/// </summary>
public static class RoomAssembler
{
    public class Result
    {
        public List<GameObject> spawnedRooms = new List<GameObject>();
        public GameObject entryRoom; // the (0,0) cell — player spawns here
    }

    private static readonly Vector2Int[] NeighborOffsets =
    {
        new Vector2Int(0, 1),   // North
        new Vector2Int(1, 0),   // East
        new Vector2Int(0, -1),  // South
        new Vector2Int(-1, 0),  // West
    };

    private static readonly DoorDirections[] DirForOffset =
    {
        DoorDirections.North,
        DoorDirections.East,
        DoorDirections.South,
        DoorDirections.West,
    };

    public static Result Assemble(HouseData house, Transform parent, float cellSize)
    {
        var result = new Result();

        if (house.possibleRooms == null || house.possibleRooms.Length == 0)
        {
            Debug.LogError("RoomAssembler: HouseData has no possibleRooms configured.");
            return result;
        }

        var cells = GenerateLayout(Mathf.Max(1, house.roomCount));
        var requiredDoors = ComputeRequiredDoors(cells);

        bool first = true;
        foreach (var cell in cells)
        {
            var slot = house.possibleRooms[Random.Range(0, house.possibleRooms.Length)];
            var prefab = PickBestVariant(slot, requiredDoors[cell]);

            if (prefab == null)
            {
                Debug.LogWarning($"RoomAssembler: no prefab in '{slot.roomType}' has doors covering {requiredDoors[cell]} " +
                                  $"(cell {cell}). Add a variant with those doors, or add more variants to that pool.");
                continue;
            }

            Vector3 worldPos = new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);
            var instance = Object.Instantiate(prefab, worldPos, Quaternion.identity, parent);
            instance.name = $"{slot.roomType}_{prefab.name}_{cell.x}_{cell.y}";
            result.spawnedRooms.Add(instance);

            if (first)
            {
                result.entryRoom = instance;
                first = false;
            }
        }

        return result;
    }

    private static HashSet<Vector2Int> GenerateLayout(int count)
    {
        var cells = new HashSet<Vector2Int> { Vector2Int.zero };
        var frontier = new List<Vector2Int> { Vector2Int.zero };

        while (cells.Count < count && frontier.Count > 0)
        {
            int pickIndex = Random.Range(0, frontier.Count);
            var from = frontier[pickIndex];

            var order = new List<int> { 0, 1, 2, 3 };
            Shuffle(order);

            bool grew = false;
            foreach (var i in order)
            {
                var next = from + NeighborOffsets[i];
                if (cells.Contains(next)) continue;

                cells.Add(next);
                frontier.Add(next);
                grew = true;
                break;
            }

            if (!grew)
                frontier.RemoveAt(pickIndex); // boxed in on all sides, stop growing from here
        }

        return cells;
    }

    private static Dictionary<Vector2Int, DoorDirections> ComputeRequiredDoors(HashSet<Vector2Int> cells)
    {
        var required = new Dictionary<Vector2Int, DoorDirections>();
        foreach (var cell in cells)
        {
            DoorDirections req = DoorDirections.None;
            for (int i = 0; i < 4; i++)
            {
                if (cells.Contains(cell + NeighborOffsets[i]))
                    req |= DirForOffset[i];
            }
            required[cell] = req;
        }
        return required;
    }

    // Among prefabs whose doors cover `required`, prefer the ones with
    // the fewest extra doors (so we don't open doorways into nothing
    // more than we have to), and pick randomly among the best matches.
    private static GameObject PickBestVariant(RoomModuleSet slot, DoorDirections required)
    {
        int bestExtraBits = int.MaxValue;
        var candidates = new List<GameObject>();

        foreach (var prefab in slot.prefabVariants)
        {
            if (prefab == null) continue;
            var doors = prefab.GetComponent<RoomDoors>();
            if (doors == null)
            {
                Debug.LogWarning($"RoomAssembler: prefab '{prefab.name}' has no RoomDoors component, skipping it.");
                continue;
            }

            var have = doors.GetDirections();
            if ((have & required) != required) continue; // doesn't cover a needed side

            int extraBits = CountBits((int)(have & ~required));
            if (extraBits < bestExtraBits)
            {
                bestExtraBits = extraBits;
                candidates.Clear();
                candidates.Add(prefab);
            }
            else if (extraBits == bestExtraBits)
            {
                candidates.Add(prefab);
            }
        }

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    private static void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static int CountBits(int n)
    {
        int c = 0;
        while (n != 0) { c += n & 1; n >>= 1; }
        return c;
    }
}