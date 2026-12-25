using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Main menu logic. Put it on the menu scene's Canvas, drag the panels in, and point the buttons'
/// OnClick at: Continue, NewGame, OpenSettings, CloseSettings (settings "Back"), QuitGame,
/// and ConfirmNewGame / CancelNewGame on the "overwrite your save?" popup.
/// "Continue" is greyed out while there is no save yet.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject settingsPanel;
    public GameObject confirmNewGamePanel;

    [Header("Buttons")]
    public Button continueButton;
    [Tooltip("Gets keyboard/gamepad focus when there is nothing to continue.")]
    public GameObject firstSelected;

    [Header("Scenes (must be in Build Settings)")]
    public string gameSceneName = "Shop";

    private void Start()
    {
        GameFlow.ResetPause();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowMain();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        // Esc steps back out of sub-screens.
        if (confirmNewGamePanel != null && confirmNewGamePanel.activeSelf) CancelNewGame();
        else if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
    }

    public static bool HasSave()
    {
        var data = SaveSystem.Data;
        return data.hasMoney || data.houses.Count > 0;
    }

    private void ShowMain()
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);

        bool canContinue = HasSave();
        if (continueButton != null) continueButton.interactable = canContinue;

        var select = canContinue && continueButton != null ? continueButton.gameObject : firstSelected;
        if (select != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(select);
    }

    public void Continue()
    {
        GameAudio.PlayUiClick();
        StartGame();
    }

    public void NewGame()
    {
        GameAudio.PlayUiClick();

        if (HasSave() && confirmNewGamePanel != null)
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            confirmNewGamePanel.SetActive(true);
            return;
        }

        StartNewGame();
    }

    public void ConfirmNewGame()
    {
        GameAudio.PlayUiClick();
        StartNewGame();
    }

    public void CancelNewGame()
    {
        GameAudio.PlayUiClick();
        ShowMain();
    }

    public void OpenSettings()
    {
        GameAudio.PlayUiClick();
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        GameSettings.Save();
        GameAudio.PlayUiClick();
        ShowMain();
    }

    public void QuitGame()
    {
        GameAudio.PlayUiClick();
        GameFlow.QuitGame();
    }

    private void StartNewGame()
    {
        SaveSystem.DeleteSave();
        if (PlayerWallet.Instance != null) PlayerWallet.Instance.ResetToStart();
        StartGame();
    }

    private void StartGame()
    {
        StartCoroutine(GameFlow.LoadSceneRoutine(gameSceneName));
    }
}
