using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fills the generated rooms with simple box furniture. Every piece has a
/// Rigidbody so the player can shove it and poltergeist ghosts can hurl it.
/// Furniture is only placed in the four corners of a room (outside the "cross"
/// between the doors), so it never blocks a doorway at the start.
/// </summary>
public static class FurnitureSpawner
{
    private struct Item
    {
        public string name;
        public Vector3 size;
        public Color color;
        public float mass;

        public Item(string name, Vector3 size, Color color, float mass)
        {
            this.name = name;
            this.size = size;
            this.color = color;
            this.mass = mass;
        }
    }

    private static readonly Item[] Living =
    {
        new Item("Sofa", new Vector3(2.0f, 0.8f, 0.9f), new Color(0.45f, 0.30f, 0.25f), 28f),
        new Item("CoffeeTable", new Vector3(1.0f, 0.45f, 0.6f), new Color(0.55f, 0.40f, 0.25f), 12f),
        new Item("Armchair", new Vector3(0.9f, 0.8f, 0.9f), new Color(0.35f, 0.45f, 0.35f), 16f),
    };

    private static readonly Item[] Kitchen =
    {
        new Item("Table", new Vector3(1.4f, 0.8f, 0.9f), new Color(0.60f, 0.45f, 0.30f), 18f),
        new Item("Chair", new Vector3(0.5f, 0.9f, 0.5f), new Color(0.50f, 0.35f, 0.25f), 6f),
        new Item("Fridge", new Vector3(0.7f, 1.8f, 0.7f), new Color(0.85f, 0.85f, 0.88f), 30f),
    };

    private static readonly Item[] Bedroom =
    {
        new Item("Bed", new Vector3(2.0f, 0.6f, 1.2f), new Color(0.55f, 0.55f, 0.75f), 30f),
        new Item("Wardrobe", new Vector3(0.9f, 1.9f, 0.6f), new Color(0.45f, 0.32f, 0.22f), 30f),
        new Item("Nightstand", new Vector3(0.5f, 0.5f, 0.5f), new Color(0.50f, 0.38f, 0.28f), 8f),
    };

    private static readonly Item[] Bathroom =
    {
        new Item("Cabinet", new Vector3(0.8f, 1.0f, 0.5f), new Color(0.80f, 0.85f, 0.85f), 14f),
        new Item("Bathtub", new Vector3(1.7f, 0.6f, 0.8f), new Color(0.90f, 0.92f, 0.95f), 30f),
    };

    private static readonly Item[] Hallway =
    {
        new Item("Bench", new Vector3(1.2f, 0.5f, 0.4f), new Color(0.50f, 0.38f, 0.28f), 10f),
        new Item("Shelf", new Vector3(0.6f, 1.2f, 0.4f), new Color(0.45f, 0.32f, 0.22f), 12f),
    };

    private static readonly Item[] None = new Item[0];

    public static List<Rigidbody> Populate(List<RoomAssembler.RoomInstance> rooms, float cellSize, float wallThickness, System.Random rng)
    {
        var result = new List<Rigidbody>();

        const float corridor = 1.3f; // half-width of the free "cross" between doors
        float interior = cellSize / 2f - wallThickness - 0.05f;

        foreach (var room in rooms)
        {
            var items = ItemsFor(room.type);
            if (items.Length == 0) continue;

            int count = CountFor(room.type, rng);
            var placed = new List<Rect>();

            for (int i = 0; i < count; i++)
            {
                var item = items[rng.Next(items.Length)];

                for (int attempt = 0; attempt < 12; attempt++)
                {
                    bool rotate = rng.Next(2) == 0;
                    float ex = rotate ? item.size.z : item.size.x; // extent along X after rotation
                    float ez = rotate ? item.size.x : item.size.z; // extent along Z after rotation

                    float minX = corridor + ex / 2f, maxX = interior - ex / 2f;
                    float minZ = corridor + ez / 2f, maxZ = interior - ez / 2f;
                    if (maxX < minX || maxZ < minZ) break;

                    float x = Mathf.Lerp(minX, maxX, (float)rng.NextDouble()) * (rng.Next(2) == 0 ? -1f : 1f);
                    float z = Mathf.Lerp(minZ, maxZ, (float)rng.NextDouble()) * (rng.Next(2) == 0 ? -1f : 1f);

                    var rect = new Rect(x - ex / 2f - 0.1f, z - ez / 2f - 0.1f, ex + 0.2f, ez + 0.2f);

                    bool overlaps = false;
                    foreach (var r in placed)
                    {
                        if (r.Overlaps(rect))
                        {
                            overlaps = true;
                            break;
                        }
                    }
                    if (overlaps) continue;

                    placed.Add(rect);
                    result.Add(Spawn(room.gameObject.transform, item, x, z, rotate));
                    break;
                }
            }
        }

        return result;
    }

    private static Item[] ItemsFor(RoomType type)
    {
        switch (type)
        {
            case RoomType.LivingRoom: return Living;
            case RoomType.Kitchen: return Kitchen;
            case RoomType.Bedroom: return Bedroom;
            case RoomType.Bathroom: return Bathroom;
            case RoomType.Hallway: return Hallway;
            default: return None; // Entrance stays empty
        }
    }

    private static int CountFor(RoomType type, System.Random rng)
    {
        switch (type)
        {
            case RoomType.Hallway: return rng.Next(0, 2);
            case RoomType.Bathroom: return rng.Next(1, 3);
            default: return rng.Next(2, 5);
        }
    }

    private static Rigidbody Spawn(Transform room, Item item, float x, float z, bool rotate)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Furniture_" + item.name;
        go.transform.SetParent(room, false);
        go.transform.localPosition = new Vector3(x, item.size.y / 2f + 0.01f, z);
        go.transform.localRotation = Quaternion.Euler(0f, rotate ? 90f : 0f, 0f);
        go.transform.localScale = item.size;

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null) renderer.material.color = item.color;

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = item.mass;
        rb.linearDamping = 1.5f;
        rb.angularDamping = 4f;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        return rb;
    }
}
