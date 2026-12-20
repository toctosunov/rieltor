using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Populates an already-built house with dirt to clean and ghosts to
/// banish (TЗ section 7), based on HouseData's min/max ranges. Uses its
/// own random streams derived from the layout seed (TЗ 8.1 "Condition
/// Seed" / "Event Seed"), so dirt and ghost placement can later be
/// changed independently of the room layout itself.
/// </summary>
public static class HouseContentSpawner
{
    public static HouseConditionTracker Populate(List<RoomAssembler.RoomInstance> rooms, HouseData house, int layoutSeed, Transform parent, float cellSize)
    {
        var trackerGO = new GameObject("HouseConditionTracker");
        trackerGO.transform.SetParent(parent, false);
        var tracker = trackerGO.AddComponent<HouseConditionTracker>();

        var conditionRng = new System.Random(unchecked(layoutSeed * 486187739 + 1));
        var eventRng = new System.Random(unchecked(layoutSeed * 1000003 + 7));

        int dirtLevel = conditionRng.Next(house.minDirtLevel, house.maxDirtLevel + 1);
        foreach (var room in rooms)
            SpawnDirtInRoom(room.gameObject, house, dirtLevel, cellSize, conditionRng, tracker);

        int ghostCount = eventRng.Next(house.minGhosts, house.maxGhosts + 1);
        SpawnGhosts(rooms, ghostCount, cellSize, eventRng, tracker);

        return tracker;
    }

    private static void SpawnDirtInRoom(GameObject room, HouseData house, int dirtLevel, float cellSize, System.Random rng, HouseConditionTracker tracker)
    {
        int count = Mathf.RoundToInt(Mathf.Lerp(0, house.maxDirtSpotsPerRoom, dirtLevel / 100f));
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

            go.AddComponent<DirtSpot>().Init(tracker);
        }
    }

    private static void SpawnGhosts(List<RoomAssembler.RoomInstance> rooms, int ghostCount, float cellSize, System.Random rng, HouseConditionTracker tracker)
    {
        // Keep the entrance ghost-free so the player always has a safe room to start in.
        var eligible = rooms.Where(r => r.type != RoomType.Entrance).ToList();
        if (eligible.Count == 0) eligible = rooms;
        if (eligible.Count == 0) return;

        float half = Mathf.Max(0.5f, cellSize / 2f - 1f);

        for (int i = 0; i < ghostCount; i++)
        {
            var room = eligible[rng.Next(eligible.Count)];

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Ghost";
            go.transform.SetParent(room.gameObject.transform, false);
            go.transform.localPosition = new Vector3(NextFloat(rng, -half, half), 1.6f, NextFloat(rng, -half, half));
            go.transform.localScale = Vector3.one * 0.8f;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.85f, 0.9f, 1f);

            go.AddComponent<Ghost>().Init(tracker);
        }
    }

    private static float NextFloat(System.Random rng, float min, float max) => (float)(rng.NextDouble() * (max - min) + min);
}
