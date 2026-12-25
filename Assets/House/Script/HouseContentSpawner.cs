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
///
/// Dirt spots and ghosts are numbered in spawn order. Because everything is
/// generated from the seed, the save file only has to remember those numbers:
/// on the next visit, finished items are skipped (their random numbers are still
/// consumed, so everything else lands exactly where it did before).
/// </summary>
public static class HouseContentSpawner
{
    private const float GhostHoverHeight = 1.12f;

    // Bump when the spawning logic changes in a way that shuffles dirt/ghost numbering;
    // it resets saved progress instead of applying it to the wrong objects.
    private const int ContentVersion = 1;

    public static HouseConditionTracker Populate(List<RoomAssembler.RoomInstance> rooms, HouseData house, int layoutSeed, Transform parent, float cellSize)
    {
        var trackerGO = new GameObject("HouseConditionTracker");
        trackerGO.transform.SetParent(parent, false);
        var tracker = trackerGO.AddComponent<HouseConditionTracker>();

        var record = SteamHouse.Guest?null:SaveSystem.FindHouse(house.houseId);
        tracker.BindRecord(record);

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

        ValidateSavedProgress(record, house, minDirt, maxDirt, minGhosts, maxGhosts);

        int dirtLevel = conditionRng.Next(minDirt, Mathf.Max(minDirt, maxDirt) + 1);
        int dirtIndex = 0;
        foreach (var room in rooms)
            SpawnDirtInRoom(room.gameObject, house, dirtLevel, cellSize, conditionRng, tracker, ref dirtIndex);

        var furniture = FurnitureSpawner.Populate(rooms, cellSize, house.wallThickness, furnitureRng, dirtLevel, house.doorWidth);
        SteamHouse.Furniture=furniture;

        foreach(var room in rooms)
            MessPlacement.Dress(room.gameObject.transform,cellSize/2-house.wallThickness);

        // Reserve the same furniture surfaces even after a previous visit.
        foreach(var room in rooms)
            foreach(var spot in room.gameObject.GetComponentsInChildren<DirtSpot>())
                if(tracker.IsDirtAlreadyCleaned(spot.Index)){
                    spot.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(spot.gameObject);
                }

        int ghostCount = eventRng.Next(minGhosts, Mathf.Max(minGhosts, maxGhosts) + 1);
        SpawnGhosts(rooms, ghostCount, cellSize, parent, eventRng, tracker, furniture);

        return tracker;
    }

    // A stable fingerprint (string.GetHashCode / HashCode.Combine change between runs, so don't use them).
    private static void ValidateSavedProgress(HousePurchaseRecord record, HouseData house, int minDirt, int maxDirt, int minGhosts, int maxGhosts)
    {
        if (record == null) return;

        int hash = ContentVersion;
        unchecked
        {
            hash = hash * 31 + minDirt;
            hash = hash * 31 + maxDirt;
            hash = hash * 31 + house.maxDirtSpotsPerRoom;
            hash = hash * 31 + minGhosts;
            hash = hash * 31 + maxGhosts;
        }

        if (record.contentHash == hash) return;

        if (record.cleanedDirt.Count > 0 || record.exorcisedGhosts.Count > 0)
            Debug.LogWarning($"HouseContentSpawner: dirt/ghost settings of '{house.name}' changed since the last visit, saved cleaning progress was reset.");

        record.cleanedDirt.Clear();
        record.exorcisedGhosts.Clear();
        record.contentHash = hash;
        SaveSystem.MarkDirty();
    }

    private static void SpawnDirtInRoom(GameObject room, HouseData house, int dirtLevel, float cellSize, System.Random rng,
        HouseConditionTracker tracker, ref int dirtIndex)
    {
        // Ceil: any dirt level above 0 gives every room at least one spot.
        int count = Mathf.CeilToInt(Mathf.Lerp(0, house.maxDirtSpotsPerRoom, dirtLevel / 100f));
        float half = Mathf.Max(0.5f, cellSize / 2f - 1f); // keep dirt away from the walls

        for (int i = 0; i < count; i++)
        {
            // Always draw the random numbers, so skipped (already cleaned) spots don't shift the rest.
            float x = NextFloat(rng, -half, half);
            float z = NextFloat(rng, -half, half);
            int index = dirtIndex++;



            var go = new GameObject("Mess "+index);
            go.transform.SetParent(room.transform,false);
            go.transform.localPosition=new Vector3(x,0,z);
            go.transform.localScale=Vector3.one*.56f;
            go.AddComponent<DirtSpot>().Init(tracker, index);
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

            var go = new GameObject("Visitor",typeof(CapsuleCollider));
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.8f;

            // Trigger + kinematic body: ghosts never push the player or furniture around.
            var col = go.GetComponent<Collider>();
            col.isTrigger = true;
            ((CapsuleCollider)col).height=1.32f;
            ((CapsuleCollider)col).radius=.48f;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var ghost = go.AddComponent<Ghost>();
            ghost.roomHalfSize = half;
            ConfigureRandomGhost(ghost, rng);
            go.name = $"Ghost_{ghost.type}";

            // Banished in an earlier visit: it was built only to keep the random sequence identical.
            if (tracker.IsGhostAlreadyExorcised(i))
            {
                tracker.RegisterGhost(true);
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
                continue;
            }

            ghost.Init(tracker, waypoints, furniture, i);
        }
    }

    private static void ConfigureRandomGhost(Ghost ghost, System.Random rng)
    {
        double roll = rng.NextDouble();

        if (roll < 0.40)
        {
            // Appears at a distance and rushes at the player.
            ghost.type = GhostType.Wanderer;
            ghost.hiddenMin = NextFloat(rng, 18f, 24f);
            ghost.hiddenMax = ghost.hiddenMin + NextFloat(rng, 8f, 16f);
            ghost.lifetime = NextFloat(rng, 8f, 11f);
            ghost.appearMin = 5f;
            ghost.appearMax = 7f;
            ghost.moveSpeed = NextFloat(rng, 4f, 5.5f);
            ghost.scareAmount = 18f;
        }
        else if (roll < 0.70)
        {
            // Appears right behind the player and creeps closer.
            ghost.type = GhostType.Stalker;
            ghost.hiddenMin = NextFloat(rng, 28f, 36f);
            ghost.hiddenMax = ghost.hiddenMin + NextFloat(rng, 10f, 18f);
            ghost.lifetime = NextFloat(rng, 12f, 16f);
            ghost.appearMin = 3.5f;
            ghost.appearMax = 5f;
            ghost.moveSpeed = NextFloat(rng, 1.6f, 2.2f);
            ghost.scareAmount = 24f;
        }
        else
        {
            // Throws furniture, often from nowhere.
            ghost.type = GhostType.Poltergeist;
            ghost.hiddenMin = NextFloat(rng, 14f, 20f);
            ghost.hiddenMax = ghost.hiddenMin + NextFloat(rng, 8f, 14f);
            ghost.lifetime = NextFloat(rng, 8f, 10f);
            ghost.appearMin = 2.5f;
            ghost.appearMax = 3.5f;
            ghost.furnitureCooldown = NextFloat(rng, 3f, 4.5f);
            ghost.scareAmount = 14f;
        }

    }

    private static float NextFloat(System.Random rng, float min, float max) => (float)(rng.NextDouble() * (max - min) + min);
}
