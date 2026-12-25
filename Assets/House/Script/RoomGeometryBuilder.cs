using UnityEngine;

/// <summary>
/// Builds one room's physical geometry from plain primitives (TЗ section 4,
/// simplified to boxes instead of Blender modules): a floor, a ceiling, and
/// four walls, with a gap left open wherever GraphLayoutPlacer said a door
/// is needed. No pre-made room prefabs required - everything is generated
/// at runtime from HouseData's size/thickness settings.
///
/// Swap this out later for real modular wall/door/window prefabs without
/// touching RoomAssembler, HouseGraph or GraphLayoutPlacer - they only deal
/// in cells and door directions, not how a room is actually built.
/// </summary>
public static class RoomGeometryBuilder
{
    // Cached lookup of the "Walls" layer index, so Cinemachine's
    // CinemachineCollider / CinemachineDeoccluder extension can be told to
    // avoid exactly the generated room geometry (floor/ceiling/walls) and
    // stop the camera clipping through walls. -2 means "not looked up yet".
    private static int _cachedWallsLayer = -2;

    public static GameObject Build(Transform parent, Vector2Int cell, float cellSize, DoorDirections doors, RoomType type, HouseData house)
    {
        var root = new GameObject($"{type}_{cell.x}_{cell.y}");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);

        float half = cellSize / 2f;
        float wallHeight = house.wallHeight;
        float wallThickness = house.wallThickness;
        float doorWidth = Mathf.Min(Mathf.Max(1.55f,house.doorWidth), cellSize - 0.4f);
        float floorThickness = house.floorThickness;

        int wallsLayer = GetWallsLayer();

        BuildFloor(root.transform, cellSize, floorThickness, type, wallsLayer);
        BuildCeiling(root.transform, cellSize, floorThickness, wallHeight, wallsLayer);

        BuildWallSide(root.transform, DoorDirections.North, doors, cellSize, half, wallHeight, wallThickness, doorWidth, wallsLayer);
        BuildWallSide(root.transform, DoorDirections.South, doors, cellSize, half, wallHeight, wallThickness, doorWidth, wallsLayer);
        BuildWallSide(root.transform, DoorDirections.East, doors, cellSize, half, wallHeight, wallThickness, doorWidth, wallsLayer);
        BuildWallSide(root.transform, DoorDirections.West, doors, cellSize, half, wallHeight, wallThickness, doorWidth, wallsLayer);

        // Spawn point at the room's center. Requires a "PlayerSpawn" tag to
        // exist in the project (Edit -> Project Settings -> Tags and Layers).
        var spawn = new GameObject("SpawnPoint");
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.localPosition = new Vector3(0f, 1f, 0f);
        spawn.tag = "PlayerSpawn";

        return root;
    }

    private static Material shell;

    private static GameObject CreateSurface()
    {
        // Runtime primitives may carry the built-in Standard shader in a URP player.
        if (!shell) shell = Resources.Load<Material>("Interiors/RoomShell");
        var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
        surface.GetComponent<MeshRenderer>().sharedMaterial = shell;
        return surface;
    }

    private static void BuildFloor(Transform parent, float cellSize, float thickness, RoomType type, int layer)
    {
        var floor = CreateSurface();
        floor.name = "Floor";
        floor.transform.SetParent(parent, false);
        floor.transform.localPosition = new Vector3(0f, -thickness / 2f, 0f);
        floor.transform.localScale = new Vector3(cellSize, thickness, cellSize);
        
        SetLayer(floor, layer);
    }

    private static void BuildCeiling(Transform parent, float cellSize, float thickness, float wallHeight, int layer)
    {
        var ceiling = CreateSurface();
        ceiling.name = "Ceiling";
        ceiling.transform.SetParent(parent, false);
        ceiling.transform.localPosition = new Vector3(0f, wallHeight + thickness / 2f, 0f);
        ceiling.transform.localScale = new Vector3(cellSize, thickness, cellSize);
        SetLayer(ceiling, layer);
    }

    private static void BuildWallSide(Transform parent, DoorDirections side, DoorDirections doors, float cellSize, float half,
        float wallHeight, float wallThickness, float doorWidth, int layer)
    {
        bool hasDoor = (doors & side) != 0;
        bool runsAlongX = side == DoorDirections.North || side == DoorDirections.South;

        float wallX, wallZ;
        switch (side)
        {
            case DoorDirections.North: wallX = 0f; wallZ = half - wallThickness / 2f; break;
            case DoorDirections.South: wallX = 0f; wallZ = -half + wallThickness / 2f; break;
            case DoorDirections.East: wallX = half - wallThickness / 2f; wallZ = 0f; break;
            default /* West */: wallX = -half + wallThickness / 2f; wallZ = 0f; break;
        }

        if (!hasDoor)
        {
            Vector3 size = runsAlongX
                ? new Vector3(cellSize, wallHeight, wallThickness)
                : new Vector3(wallThickness, wallHeight, cellSize);
            CreateWallCube(parent, side.ToString(), new Vector3(wallX, wallHeight / 2f, wallZ), size, layer);
            return;
        }

        float segmentLength = (cellSize - doorWidth) / 2f;
        if (segmentLength <= 0.05f)
            return; // doorway would span (almost) the whole side - leave it fully open

        float segOffset = doorWidth / 2f + segmentLength / 2f;

        if (runsAlongX)
        {
            Vector3 size = new Vector3(segmentLength, wallHeight, wallThickness);
            CreateWallCube(parent, side + "_A", new Vector3(wallX - segOffset, wallHeight / 2f, wallZ), size, layer);
            CreateWallCube(parent, side + "_B", new Vector3(wallX + segOffset, wallHeight / 2f, wallZ), size, layer);
        }
        else
        {
            Vector3 size = new Vector3(wallThickness, wallHeight, segmentLength);
            CreateWallCube(parent, side + "_A", new Vector3(wallX, wallHeight / 2f, wallZ - segOffset), size, layer);
            CreateWallCube(parent, side + "_B", new Vector3(wallX, wallHeight / 2f, wallZ + segOffset), size, layer);
        }
    }

    private static void CreateWallCube(Transform parent, string name, Vector3 localPos, Vector3 size, int layer)
    {
        var wall = CreateSurface();
        wall.name = $"Wall_{name}";
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = size;
        SetLayer(wall, layer);
    }

    private static void TintRenderer(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if(renderer!=null) {
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",color);
            renderer.SetPropertyBlock(props);
        }
    }

    private static int GetWallsLayer()
    {
        if (_cachedWallsLayer == -2)
        {
            _cachedWallsLayer = LayerMask.NameToLayer("Walls");
            if (_cachedWallsLayer == -1)
                Debug.LogWarning("RoomGeometryBuilder: no 'Walls' layer found (Edit > Project Settings > Tags and Layers > Layers, add a user layer named exactly 'Walls'). " +
                                  "Generated rooms will stay on the Default layer, so Cinemachine's collider extension won't be able to target them specifically.");
        }
        return _cachedWallsLayer;
    }

    private static void SetLayer(GameObject go, int layer)
    {
        if (layer >= 0) go.layer = layer;
    }

    // Just so different room types are visually distinguishable before real
    // materials/furniture exist. Remove once you have real floor textures.
    private static Color GetColorForType(RoomType type)
    {
        switch (type)
        {
            case RoomType.Entrance: return new Color(0.80f, 0.80f, 0.60f);
            case RoomType.Hallway: return new Color(0.70f, 0.70f, 0.70f);
            case RoomType.LivingRoom: return new Color(0.60f, 0.80f, 0.60f);
            case RoomType.Kitchen: return new Color(0.90f, 0.70f, 0.50f);
            case RoomType.Bedroom: return new Color(0.60f, 0.60f, 0.90f);
            case RoomType.Bathroom: return new Color(0.60f, 0.90f, 0.90f);
            default: return Color.white;
        }
    }
}
