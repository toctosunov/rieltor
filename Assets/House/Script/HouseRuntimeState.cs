/// <summary>
/// Scene-local handle to the current house's progress tracker, so UI
/// scripts (ProgressHUD, a future sell-the-house screen) can find it
/// without needing a direct reference wired up in the Inspector.
/// </summary>
public static class HouseRuntimeState
{
    public static HouseConditionTracker CurrentHouseCondition;
}
