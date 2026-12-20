using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns one HouseData into a real house in the scene:
/// 1. HouseGraphGenerator builds the abstract room graph (seeded).
/// 2. GraphLayoutPlacer embeds it onto a grid and works out doors.
/// 3. RoomGeometryBuilder generates each room's actual geometry
///    (floor/ceiling/walls with door gaps) from that information.
/// 4. Validates the result (TЗ section 9) and retries with a new
///    seed on failure, up to house.maxGenerationAttempts.
/// 5. HouseContentSpawner populates the finished house with dirt
///    and ghosts (TЗ section 7).
/// </summary>
public static class RoomAssembler
{
    public class RoomInstance
    {
        public GameObject gameObject;
        public RoomType type;
    }

    public class Result
    {
        public List<RoomInstance> spawnedRooms = new List<RoomInstance>();
        public GameObject entryRoom;
        public int usedSeed;
        public bool success;
        public HouseConditionTracker conditionTracker;
    }

    public static Result Assemble(HouseData house, Transform parent, float cellSize, int seed)
    {
        var result = new Result { usedSeed = seed };
        int attempts = Mathf.Max(1, house.maxGenerationAttempts);

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            unchecked
            {
                // Salt the seed per attempt so a retry explores a different
                // layout instead of deterministically failing the same way.
                int attemptSeed = seed + attempt * 7919;
                var rng = new System.Random(attemptSeed);

                var graph = HouseGraphGenerator.Generate(house, rng);

                if (!GraphLayoutPlacer.TryPlace(graph, rng, out var placement))
                {
                    Debug.LogWarning($"RoomAssembler: layout placement failed on attempt {attempt + 1}/{attempts}, retrying.");
                    continue;
                }

                ClearSpawned(result);
                BuildRooms(house, graph, placement, parent, cellSize, result);

                if (!ValidateReachability(graph, placement))
                {
                    Debug.LogWarning($"RoomAssembler: validation failed (unreachable rooms) on attempt {attempt + 1}/{attempts}, retrying.");
                    continue;
                }

                result.success = true;
                result.conditionTracker = HouseContentSpawner.Populate(result.spawnedRooms, house, seed, parent, cellSize);
                return result;
            }
        }

        Debug.LogError("RoomAssembler: failed to generate a valid house layout after all attempts.");
        return result;
    }

    public static Result Assemble(HouseData house, Transform parent, float cellSize)
        => Assemble(house, parent, cellSize, UnityEngine.Random.Range(int.MinValue, int.MaxValue));

    private static void BuildRooms(HouseData house, HouseGraph graph, GraphLayoutPlacer.PlacementResult placement,
        Transform parent, float cellSize, Result result)
    {
        foreach (var node in graph.nodes)
        {
            if (!placement.cellOfNode.TryGetValue(node.id, out var cell))
                continue; // node never got placed; ValidateReachability will catch this

            placement.doorsOfNode.TryGetValue(node.id, out var doors);

            var roomGO = RoomGeometryBuilder.Build(parent, cell, cellSize, doors, node.type, house);
            result.spawnedRooms.Add(new RoomInstance { gameObject = roomGO, type = node.type });

            if (node.id == graph.entranceNodeId)
                result.entryRoom = roomGO;
        }
    }

    // GraphLayoutPlacer's BFS only ever visits nodes reachable from the
    // entrance, so "every node got a cell" doubles as "every room is
    // reachable from the front door" (TЗ section 9, checks 1-2).
    private static bool ValidateReachability(HouseGraph graph, GraphLayoutPlacer.PlacementResult placement)
    {
        return placement.cellOfNode.Count == graph.nodes.Count;
    }

    private static void ClearSpawned(Result result)
    {
        foreach (var room in result.spawnedRooms)
            if (room.gameObject != null) UnityEngine.Object.Destroy(room.gameObject);
        result.spawnedRooms.Clear();
        result.entryRoom = null;
    }
}
