using UnityEngine;

/// <summary>
/// Put this on the ROOT object of every room prefab. Tick the sides
/// that actually have a doorway/opening in that room's model. The
/// RoomAssembler reads this to decide which rooms can be neighbors.
/// </summary>
public class RoomDoors : MonoBehaviour
{
    public bool north;
    public bool east;
    public bool south;
    public bool west;

    public DoorDirections GetDirections()
    {
        DoorDirections d = DoorDirections.None;
        if (north) d |= DoorDirections.North;
        if (east) d |= DoorDirections.East;
        if (south) d |= DoorDirections.South;
        if (west) d |= DoorDirections.West;
        return d;
    }

#if UNITY_EDITOR
    // Draws arrows in the Scene view on each open side, so you can see
    // at a glance which doors you've ticked while building a room prefab.
    void OnDrawGizmosSelected()
    {
        var pos = transform.position + Vector3.up * 1.5f;
        Gizmos.color = Color.cyan;
        if (north) Gizmos.DrawLine(pos, pos + transform.forward * 3f);
        if (south) Gizmos.DrawLine(pos, pos - transform.forward * 3f);
        if (east) Gizmos.DrawLine(pos, pos + transform.right * 3f);
        if (west) Gizmos.DrawLine(pos, pos - transform.right * 3f);
    }
#endif
}