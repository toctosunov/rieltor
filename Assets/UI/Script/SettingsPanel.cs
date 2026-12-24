using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The options screen. Put it on the settings panel (build it once, make it a prefab and
/// reuse it in the main menu and the pause menu) and drag the controls into the slots.
/// Every control is optional. A "Back" button just needs its OnClick pointed at
/// MainMenu.CloseSettings or PauseMenu.CloseSettings.
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    [Header("Controls")]
    public Slider masterVolume;            // 0..1
    public Slider cameraSensitivity;       // 0.2..3 (multiplier)
    public Toggle fullscreen;

    [Header("Value labels (optional)")]
    public TMP_Text masterVolumeValue;
    public TMP_Text cameraSensitivityValue;

    private void Awake()
    {
        if (masterVolume != null)
        {
            masterVolume.minValue = 0f;
            masterVolume.maxValue = 1f;
            masterVolume.onValueChanged.AddListener(OnMasterChanged);
        }

        if (cameraSensitivity != null)
        {
            cameraSensitivity.minValue = 0.2f;
            cameraSensitivity.maxValue = 3f;
            cameraSensitivity.onValueChanged.AddListener(OnSensitivityChanged);
        }

        if (fullscreen != null)
            fullscreen.onValueChanged.AddListener(OnFullscreenChanged);
    }

    private void OnEnable()
    {
        // Show the saved values without triggering the change handlers.
        if (masterVolume != null) masterVolume.SetValueWithoutNotify(GameSettings.MasterVolume);
        if (cameraSensitivity != null) cameraSensitivity.SetValueWithoutNotify(GameSettings.CameraSensitivity);
        if (fullscreen != null) fullscreen.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        RefreshLabels();
    }

    private void OnDisable()
    {
        GameSettings.Save();
    }

    private void OnMasterChanged(float value)
    {
        GameSettings.SetMasterVolume(value);
        RefreshLabels();
    }

    private void OnSensitivityChanged(float value)
    {
        GameSettings.SetCameraSensitivity(value);
        RefreshLabels();
    }

    private void OnFullscreenChanged(bool value)
    {
        GameSettings.SetFullscreen(value);
        GameAudio.PlayUiClick();
    }

    private void RefreshLabels()
    {
        if (masterVolumeValue != null) masterVolumeValue.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
        if (cameraSensitivityValue != null) cameraSensitivityValue.text = GameSettings.CameraSensitivity.ToString("0.0") + "x";
    }
}
