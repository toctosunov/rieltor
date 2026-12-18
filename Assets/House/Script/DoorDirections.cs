using System;

/// <summary>
/// Which sides of a room cell have a doorway. Bitflags so a room can
/// have doors on several sides at once.
/// </summary>
[Flags]
public enum DoorDirections
{
    None = 0,
    North = 1 << 0,
    East = 1 << 1,
    South = 1 << 2,
    West = 1 << 3,
}