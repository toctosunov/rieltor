using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The player's fear meter. Ghosts call Scare() when they reach the player:
/// the screen flashes red and fear slows the player down until it fades away.
/// Lives on the player; HouseSceneEntry adds it automatically.
/// Shows itself through the scene's GameHUD (fear bar / text / flash image); only if the
/// scene has no GameHUD does it build a bare-bones runtime version.
/// </summary>
public class PlayerFear : MonoBehaviour
{
    public static PlayerFear Instance { get; private set; }

    [Header("Fear")]
    public float maxFear = 100f;
    public float decayPerSecond = 3f;
    [Tooltip("How much slower the player moves at 100% fear (0.5 = half speed).")]
    [Range(0f, 0.9f)] public float maxSlowdown = 0.5f;

    public float Fear { get; private set; }
    public float SpeedMultiplier => 1f - maxSlowdown * Mathf.Clamp01(Fear / maxFear);
    public event Action<float> OnScared;

    private Image _flash;
    private Image _bar;
    private TextMeshProUGUI _text;
    private float _flashAlpha;
    private int _shownFear = -1;

    private void Awake()
    {
        Instance = this;

        var hud = GameHUD.Instance;
        if (hud != null)
        {
            // The scene has its own HUD: use what is assigned there, show nothing for empty slots.
            _flash = hud.fearFlash;
            _bar = hud.fearBar;
            _text = hud.fearText;
        }
        else
        {
            _flash = RuntimeHud.CreateOverlay("FearFlash", new Color(0.6f, 0f, 0f, 0f));
            _text = RuntimeHud.CreateText(
                "FearText",
                anchor: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPosition: new Vector2(30f, -95f),
                size: new Vector2(700f, 60f),
                alignment: TextAlignmentOptions.TopLeft,
                fontSize: 32f);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Scare(float amount)
    {
        Fear = Mathf.Min(maxFear, Fear + amount);
        _flashAlpha = Mathf.Max(_flashAlpha, Mathf.Clamp(0.2f + amount / 50f, 0.2f, 0.7f));
        if (amount >= 10f) GameAudio.PlayScare();
        OnScared?.Invoke(amount);
    }

    private void Update()
    {
        if (Fear > 0f)
            Fear = Mathf.Max(0f, Fear - decayPerSecond * Time.deltaTime);

        if (_flashAlpha > 0f)
            _flashAlpha = Mathf.Max(0f, _flashAlpha - Time.deltaTime * 1.2f);

        if (_flash != null)
        {
            var c = _flash.color;
            c.a = _flashAlpha;
            _flash.color = c;
        }

        if (_bar != null)
            _bar.fillAmount = Mathf.Clamp01(Fear / maxFear);

        int shown = Mathf.RoundToInt(Fear);
        if (_text != null && shown != _shownFear)
        {
            _shownFear = shown;
            _text.text = $"Страх: {shown}%";
        }
    }
}
