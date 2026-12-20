using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Populates an already-built house with furniture, dirt to clean and ghosts to
/// banish (TЗ section 7), based on HouseData's min/max ranges. Uses its
/// own random streams derived from the layout seed (TЗ 8.1 "Condition
/// Seed" / "Event Seed"), so dirt and ghost placement can later be
/// changed independently of the room layout itself.
/// </summary>
public static class HouseContentSpawner
{
    private const float GhostHoverHeight = 1.6f;

    public static HouseConditionTracker Populate(List<RoomAssembler.RoomInstance> rooms, HouseData house, int layoutSeed, Transform parent, float cellSize)
    {
        var trackerGO = new GameObject("HouseConditionTracker");
        trackerGO.transform.SetParent(parent, false);
        var tracker = trackerGO.AddComponent<HouseConditionTracker>();

        var conditionRng = new System.Random(unchecked(layoutSeed * 486187739 + 1));
        var eventRng = new System.Random(unchecked(layoutSeed * 1000003 + 7));
        var furnitureRng = new System.Random(unchecked(layoutSeed * 7919 + 13));

        // An all-zero range means the HouseData asset was never filled in
        // (old assets deserialize to zeros), which silently produced a house
        // with no dirt and no ghosts. Fall back to sane defaults and say so.
        int minDirt = house.minDirtLevel, maxDirt = house.maxDirtLevel;
        if (minDirt <= 0 && maxDirt <= 0)
        {
            Debug.LogWarning($"HouseContentSpawner: '{house.name}' has Min/Max Dirt Level = 0, using 30-70. Set real values in the HouseData asset.");
            minDirt = 30;
            maxDirt = 70;
        }

        int minGhosts = house.minGhosts, maxGhosts = house.maxGhosts;
        if (minGhosts <= 0 && maxGhosts <= 0)
        {
            Debug.LogWarning($"HouseContentSpawner: '{house.name}' has Min/Max Ghosts = 0, using 2-4. Set real values in the HouseData asset.");
            minGhosts = 2;
            maxGhosts = 4;
        }

        int dirtLevel = conditionRng.Next(minDirt, Mathf.Max(minDirt, maxDirt) + 1);
        foreach (var room in rooms)
            SpawnDirtInRoom(room.gameObject, house, dirtLevel, cellSize, conditionRng, tracker);

        var furniture = FurnitureSpawner.Populate(rooms, cellSize, house.wallThickness, furnitureRng);

        int ghostCount = eventRng.Next(minGhosts, Mathf.Max(minGhosts, maxGhosts) + 1);
        SpawnGhosts(rooms, ghostCount, cellSize, parent, eventRng, tracker, furniture);

        return tracker;
    }

    private static void SpawnDirtInRoom(GameObject room, HouseData house, int dirtLevel, float cellSize, System.Random rng, HouseConditionTracker tracker)
    {
        // Ceil: any dirt level above 0 gives every room at least one spot.
        int count = Mathf.CeilToInt(Mathf.Lerp(0, house.maxDirtSpotsPerRoom, dirtLevel / 100f));
        float half = Mathf.Max(0.5f, cellSize / 2f - 1f); // keep dirt away from the walls

        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "DirtSpot";
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = new Vector3(NextFloat(rng, -half, half), 0.05f, NextFloat(rng, -half, half));
            go.transform.localScale = new Vector3(0.4f, 0.08f, 0.4f);

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.35f, 0.25f, 0.15f);

            // Trigger: the player can walk over it without snagging, the interactor still finds it.
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            go.AddComponent<DirtSpot>().Init(tracker);
        }
    }

    private static void SpawnGhosts(List<RoomAssembler.RoomInstance> rooms, int ghostCount, float cellSize, Transform parent,
        System.Random rng, HouseConditionTracker tracker, List<Rigidbody> furniture)
    {
        // Keep the entrance ghost-free at the start so the player always has a safe room to begin in.
        var eligible = rooms.Where(r => r.type != RoomType.Entrance).ToList();
        if (eligible.Count == 0) eligible = rooms;
        if (eligible.Count == 0) return;

        // Ghosts roam between the centres of all rooms.
        var waypoints = rooms
            .Select(r => r.gameObject.transform.position + Vector3.up * GhostHoverHeight)
            .ToList();

        float half = Mathf.Max(0.5f, cellSize / 2f - 1f);

        for (int i = 0; i < ghostCount; i++)
        {
            var room = eligible[rng.Next(eligible.Count)];
            Vector3 pos = room.gameObject.transform.position
                          + new Vector3(NextFloat(rng, -half, half), GhostHoverHeight, NextFloat(rng, -half, half));

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.8f;

            // Trigger + kinematic body: ghosts never push the player or furniture around.
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var ghost = go.AddComponent<Ghost>();
            ConfigureRandomGhost(ghost, rng, go.GetComponent<Renderer>());
            go.name = $"Ghost_{ghost.type}";

            ghost.Init(tracker, waypoints, furniture);
        }
    }

    // Random type + stats. Colour hints at the type:
    // bluish = Wanderer, reddish = Stalker, greenish = Poltergeist.
    private static void ConfigureRandomGhost(Ghost ghost, System.Random rng, Renderer renderer)
    {
        double roll = rng.NextDouble();
        Color color;

        if (roll < 0.40)
        {
            ghost.type = GhostType.Wanderer;
            ghost.moveSpeed = NextFloat(rng, 2.6f, 3.6f);
            ghost.detectRange = 9f;
            ghost.scareCooldown = NextFloat(rng, 8f, 12f);
            ghost.scareAmount = 16f;
            color = new Color(0.85f, 0.90f, 1.00f);
        }
        else if (roll < 0.70)
        {
            ghost.type = GhostType.Stalker;
            ghost.moveSpeed = NextFloat(rng, 1.6f, 2.2f);
            ghost.detectRange = 60f;
            ghost.scareCooldown = NextFloat(rng, 10f, 14f);
            ghost.scareAmount = 22f;
            color = new Color(1.00f, 0.65f, 0.65f);
        }
        else
        {
            ghost.type = GhostType.Poltergeist;
            ghost.moveSpeed = NextFloat(rng, 2.0f, 3.0f);
            ghost.detectRange = 10f;
            ghost.scareCooldown = NextFloat(rng, 10f, 14f);
            ghost.scareAmount = 14f;
            ghost.furnitureCooldown = NextFloat(rng, 5f, 9f);
            color = new Color(0.70f, 0.95f, 0.70f);
        }

        if (renderer != null) renderer.material.color = color;
    }

    private static float NextFloat(System.Random rng, float min, float max) => (float)(rng.NextDouble() * (max - min) + min);
}
