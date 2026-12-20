using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Embeds an abstract HouseGraph onto a 2D grid (TЗ section 3.2: модульная
/// сетка), so that graph-connected rooms end up in physically adjacent
/// cells. Also works out which grid sides need a doorway for each room,
/// which RoomAssembler uses to pick a matching prefab variant.
///
/// Because HouseGraphGenerator only ever builds trees with max degree 4,
/// a simple breadth-first placement (place each child in a free neighboring
/// cell) always succeeds for a well-formed graph. TryPlace still returns
/// false instead of throwing if it ever can't find a free cell, so
/// RoomAssembler can retry with a different seed rather than crash.
/// </summary>
public static class GraphLayoutPlacer
{
    public class PlacementResult
    {
        public Dictionary<int, Vector2Int> cellOfNode = new Dictionary<int, Vector2Int>();
        public Dictionary<int, DoorDirections> doorsOfNode = new Dictionary<int, DoorDirections>();
    }

    private static readonly Vector2Int[] Offsets =
    {
        new Vector2Int(0, 1),   // North
        new Vector2Int(1, 0),   // East
        new Vector2Int(0, -1),  // South
        new Vector2Int(-1, 0),  // West
    };

    private static readonly DoorDirections[] Dirs =
    {
        DoorDirections.North,
        DoorDirections.East,
        DoorDirections.South,
        DoorDirections.West,
    };

    public static bool TryPlace(HouseGraph graph, System.Random rng, out PlacementResult result)
    {
        result = new PlacementResult();
        var occupied = new HashSet<Vector2Int>();

        var root = graph.GetNode(graph.entranceNodeId);
        if (root == null) return false;

        result.cellOfNode[root.id] = Vector2Int.zero;
        occupied.Add(Vector2Int.zero);

        var visited = new HashSet<int> { root.id };
        var queue = new Queue<int>();
        queue.Enqueue(root.id);

        while (queue.Count > 0)
        {
            int currentId = queue.Dequeue();
            var currentNode = graph.GetNode(currentId);
            var currentCell = result.cellOfNode[currentId];

            var children = new List<int>();
            foreach (var nId in currentNode.neighbors)
                if (!visited.Contains(nId)) children.Add(nId);
            Shuffle(children, rng);

            foreach (var childId in children)
            {
                var order = ShuffledDirectionIndices(rng);
                bool placed = false;

                foreach (var dirIndex in order)
                {
                    var candidate = currentCell + Offsets[dirIndex];
                    if (occupied.Contains(candidate)) continue;

                    result.cellOfNode[childId] = candidate;
                    occupied.Add(candidate);
                    visited.Add(childId);
                    queue.Enqueue(childId);

                    AddDoor(result.doorsOfNode, currentId, Dirs[dirIndex]);
                    AddDoor(result.doorsOfNode, childId, Opposite(Dirs[dirIndex]));

                    placed = true;
                    break;
                }

                if (!placed)
                {
                    // Boxed in: every grid side around this node is already
                    // taken by an earlier, unrelated branch. Rare for small
                    // trees, but possible. Caller should retry with a new seed.
                    return false;
                }
            }
        }

        return result.cellOfNode.Count == graph.nodes.Count;
    }

    private static void AddDoor(Dictionary<int, DoorDirections> doors, int nodeId, DoorDirections dir)
    {
        doors.TryGetValue(nodeId, out var existing);
        doors[nodeId] = existing | dir;
    }

    private static DoorDirections Opposite(DoorDirections d)
    {
        switch (d)
        {
            case DoorDirections.North: return DoorDirections.South;
            case DoorDirections.South: return DoorDirections.North;
            case DoorDirections.East: return DoorDirections.West;
            case DoorDirections.West: return DoorDirections.East;
            default: return DoorDirections.None;
        }
    }

    private static int[] ShuffledDirectionIndices(System.Random rng)
    {
        var arr = new[] { 0, 1, 2, 3 };
        for (int i = arr.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        return arr;
    }

    private static void Shuffle(List<int> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
