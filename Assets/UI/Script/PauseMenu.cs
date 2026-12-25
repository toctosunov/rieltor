using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Esc (or Start on a gamepad) opens the pause menu: time and sound are frozen and the cursor comes back.
/// Put it on the Canvas, drag the panels in, and point the buttons' OnClick at the public methods:
/// Resume, OpenSettings, CloseSettings (Back button of the settings panel), LeaveHouse,
/// GoToMainMenu, QuitGame. Buttons you don't need can simply be left out.
/// Works in the Shop scene too (use only Resume / OpenSettings / GoToMainMenu / QuitGame there).
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("Panels (both start hidden)")]
    public GameObject pausePanel;
    public GameObject settingsPanel;

    [Tooltip("Button that gets keyboard/gamepad focus when the menu opens (e.g. Resume).")]
    public GameObject firstSelected;

    [Header("Scenes (must be in Build Settings)")]
    public string shopSceneName = "Shop";
    public string mainMenuSceneName = "MainMenu";

    [Header("Options")]
    [Tooltip("Pause automatically when the game window loses focus (alt-tab).")]
    public bool pauseWhenFocusLost = true;
    [Tooltip("Switched off while paused. Put the CinemachineInputAxisController of the FreeLook camera here, so the mouse can't turn the camera behind the menu.")]
    public Behaviour[] disableWhilePaused;

    [System.NonSerialized] public HouseSelectionMenu purchaseDialog;

    private void Awake()
    {
        IsPaused = false;
        GameFlow.ResetPause();

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (!IsPaused) return;

        // Leaving the scene while paused (Leave house / Main menu): hand everything back.
        IsPaused = false;
        GameFlow.ResetPause();
        CursorLocker.ClearSuspended();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;

        bool pressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                       || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        if (!pressed || Workshop.MenuKey || LobbyChat.Typing) return;

        if (!IsPaused && purchaseDialog && purchaseDialog.CancelPendingPurchase()) return;
        if (!IsPaused) Pause();
        else if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
        else Resume();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && pauseWhenFocusLost && pausePanel != null && !IsPaused)
            Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;

        IsPaused = true;
        Time.timeScale = SteamHouse.Online?1f:0f;
        AudioListener.pause = !SteamHouse.Online;
        SetBehaviours(false);
        CursorLocker.SetSuspended(true);

        ShowPausePanel();
    }

    public void Resume()
    {
        if (!IsPaused) return;
        GameAudio.PlayUiClick();

        IsPaused = false;
        GameFlow.ResetPause();
        SetBehaviours(true);

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        CursorLocker.SetSuspended(false);
    }

    public void OpenSettings()
    {
        GameAudio.PlayUiClick();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        GameSettings.Save();
        GameAudio.PlayUiClick();
        ShowPausePanel();
    }

    /// <summary>Back to the shop (house progress is saved).</summary>
    public void LeaveHouse()
    {
        LoadScene(shopSceneName);
    }

    public void GoToMainMenu()
    {
        LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        GameAudio.PlayUiClick();
        GameFlow.QuitGame();
    }

    private void LoadScene(string sceneName)
    {
        GameAudio.PlayUiClick();
        SaveSystem.SaveIfDirty();
        StartCoroutine(GameFlow.LoadSceneRoutine(sceneName));
    }

    private void ShowPausePanel()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);

        if (firstSelected != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstSelected);
    }

    private void SetBehaviours(bool enabled)
    {
        if (disableWhilePaused == null) return;
        foreach (var b in disableWhilePaused)
            if (b != null) b.enabled = enabled;
    }
}
