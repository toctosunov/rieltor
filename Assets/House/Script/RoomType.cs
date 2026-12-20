/// <summary>
/// Room types used by the layout graph generator (TЗ section 3.1).
/// Add new values here as the room-type library grows; each value
/// needs a matching RoomModuleSet in HouseData.roomPools with real
/// prefab variants, or generation will fail for that type.
/// </summary>
public enum RoomType
{
    Entrance,
    Hallway,
    LivingRoom,
    Kitchen,
    Bedroom,
    Bathroom,
}
