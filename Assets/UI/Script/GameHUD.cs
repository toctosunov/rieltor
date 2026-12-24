using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on the scene's Canvas and drag the in-game HUD elements into its slots.
/// Scripts that need to show something (interaction prompt, fear) look here first, so
/// they use YOUR canvas instead of creating their own. Every slot is optional;
/// an empty slot just means "don't show that". (Only if this component is missing from
/// the scene do the scripts fall back to a bare-bones runtime canvas.)
/// The cleaning/ghost progress text stays on ProgressHUD.
/// </summary>
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    [Header("Interaction")]
    [Tooltip("\"Hold E to ...\" hint, shown while something can be cleaned / banished.")]
    public TextMeshProUGUI promptText;

    [Header("Fear")]
    [Tooltip("Optional \"Страх: 23%\" text.")]
    public TextMeshProUGUI fearText;
    [Tooltip("Optional bar. Set the Image's Type to Filled (Horizontal) - the script drives Fill Amount.")]
    public Image fearBar;
    [Tooltip("Full-screen Image (e.g. the fear_vignette sprite) that flashes when a ghost scares the player. Only its alpha is changed.")]
    public Image fearFlash;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
