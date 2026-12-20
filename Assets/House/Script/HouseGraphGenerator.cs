using System;

/// <summary>
/// Builds the abstract room graph for a house (TЗ section 3.1), procedurally,
/// without fixed templates: Entrance -> Hallway backbone, with LivingRoom,
/// Kitchen, Bathroom and a random number of Bedrooms branching off it.
///
/// A hallway segment only gets up to 3 branch rooms (its 4th grid side is
/// reserved for the connection back to the previous segment/entrance), so
/// when a house needs more rooms than one segment can hold, a new Hallway
/// node is chained on automatically. This keeps every node's degree <= 4,
/// which GraphLayoutPlacer needs to embed the graph on a 4-neighbor grid.
/// </summary>
public static class HouseGraphGenerator
{
    private const int MaxBranchesPerHallwaySegment = 3;

    public static HouseGraph Generate(HouseData house, Random rng)
    {
        var graph = new HouseGraph();
        int nextId = 0;

        var entrance = graph.AddNode(nextId++, RoomType.Entrance);
        graph.entranceNodeId = entrance.id;

        var hallway = graph.AddNode(nextId++, RoomType.Hallway);
        graph.Connect(entrance.id, hallway.id);

        var currentHallway = hallway;
        int branchesOnCurrent = 0;

        // Living room always exists and hangs off the hallway.
        var livingRoom = graph.AddNode(nextId++, RoomType.LivingRoom);
        AttachToHallway(graph, livingRoom, ref currentHallway, ref branchesOnCurrent, ref nextId);

        // Kitchen either opens directly off the living room (TЗ example:
        // "Гостиная соединяется с кухней") or off the hallway, for variety.
        var kitchen = graph.AddNode(nextId++, RoomType.Kitchen);
        if (rng.NextDouble() < house.kitchenAttachToLivingRoomChance)
            graph.Connect(livingRoom.id, kitchen.id);
        else
            AttachToHallway(graph, kitchen, ref currentHallway, ref branchesOnCurrent, ref nextId);

        if (house.includeBathroom)
        {
            var bathroom = graph.AddNode(nextId++, RoomType.Bathroom);
            AttachToHallway(graph, bathroom, ref currentHallway, ref branchesOnCurrent, ref nextId);
        }

        int bedroomCount = rng.Next(house.minBedrooms, house.maxBedrooms + 1);
        for (int i = 0; i < bedroomCount; i++)
        {
            var bedroom = graph.AddNode(nextId++, RoomType.Bedroom);
            AttachToHallway(graph, bedroom, ref currentHallway, ref branchesOnCurrent, ref nextId);
        }

        return graph;
    }

    private static void AttachToHallway(HouseGraph graph, RoomNode node, ref RoomNode currentHallway, ref int branchesOnCurrent, ref int nextId)
    {
        if (branchesOnCurrent >= MaxBranchesPerHallwaySegment)
        {
            var newHallway = graph.AddNode(nextId++, RoomType.Hallway);
            graph.Connect(currentHallway.id, newHallway.id);
            currentHallway = newHallway;
            branchesOnCurrent = 0;
        }

        graph.Connect(currentHallway.id, node.id);
        branchesOnCurrent++;
    }
}
