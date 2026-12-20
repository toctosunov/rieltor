using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal on-screen progress readout: "Уборка: X% | Призраки: Y%".
/// Attach to any UI Text in the house scene's Canvas; it finds the
/// current house's tracker on its own via HouseRuntimeState.
/// </summary>
public class ProgressHUD : MonoBehaviour
{
    public Text progressText;

    private HouseConditionTracker _tracker;

    IEnumerator Start()
    {
        while (HouseRuntimeState.CurrentHouseCondition == null)
            yield return null;

        _tracker = HouseRuntimeState.CurrentHouseCondition;
        _tracker.OnProgressChanged += UpdateText;
        UpdateText();
    }

    void OnDestroy()
    {
        if (_tracker != null) _tracker.OnProgressChanged -= UpdateText;
    }

    void UpdateText()
    {
        if (progressText == null || _tracker == null) return;
        progressText.text = $"Уборка: {_tracker.CleanlinessPercent:0}% | Призраки: {_tracker.GhostClearPercent:0}%";
    }
}
