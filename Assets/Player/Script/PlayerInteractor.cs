using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Finds the nearest IInteractable (DirtSpot, Ghost, ...) around the PLAYER
/// (not along the camera ray - in third person the camera always looks at the
/// player, so a camera ray can't aim at things next to them), shows its prompt
/// and drives hold-to-complete interaction.
/// The "Clean" action is read from the PlayerInput on the same GameObject
/// (bind it in Player Actions). While the key is physically held, the interaction runs.
/// Must sit on the same GameObject as the PlayerInput component
/// (HouseSceneEntry adds it automatically if the player doesn't have it).
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [Tooltip("Max distance from the player to the object. Doesn't depend on where the camera looks.")]
    public float interactRange = 3.5f;
    [Tooltip("Height above the player's pivot of the point used for line-of-sight checks.")]
    public float eyeOffset = 0.5f;
    [Tooltip("While holding, the target may drift this much further away before the hold breaks.")]
    public float holdRangeBonus = 0.7f;

    [Header("UI (optional)")]
    public TextMeshProUGUI promptText;     // created automatically if left empty

    [Header("Debug")]
    [Tooltip("Logs when an interaction starts/stops (tick it in Play Mode on the Player).")]
    public bool debugLog;

    private IInteractable _current;
    private Component _currentComp;
    private InputAction _cleanAction;
    private bool _buttonFromMessage;       // fallback, only used if the action can't be found
    private bool _isHolding;

    // The real state of the key, read straight from the action every frame.
    // (A "press" message whose "release" got lost can't leave it stuck on.)
    private bool CleanHeld => _cleanAction != null ? _cleanAction.IsPressed() : _buttonFromMessage;

    private void Awake()
    {
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
            _cleanAction = playerInput.actions.FindAction("Clean", false);

        if (_cleanAction == null)
            Debug.LogWarning("PlayerInteractor: no 'Clean' action found on the PlayerInput, falling back to OnClean messages.");

        if (promptText == null && GameHUD.Instance != null)
            promptText = GameHUD.Instance.promptText;

        // No GameHUD in the scene: build a bare-bones prompt so the game stays playable.
        if (promptText == null && GameHUD.Instance == null)
        {
            promptText = RuntimeHud.CreateText(
                "InteractPrompt",
                anchor: new Vector2(0.5f, 0.2f),
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                size: new Vector2(1400f, 80f),
                alignment: TextAlignmentOptions.Center,
                fontSize: 40f);
        }
    }

    private void OnDisable()
    {
        StopHolding();
    }

    // Input System (PlayerInput -> Send Messages), used only as a fallback

    public void OnClean(InputValue value)
    {
        _buttonFromMessage = value.isPressed;
    }

    // Logic

    private void Update()
    {
        bool held = CleanHeld;
        if (!held) StopHolding();

        // Keep the current target while holding as long as it stays reachable.
        bool keep = _isHolding && _currentComp != null && IsReachable(_currentComp, interactRange + holdRangeBonus);

        if (!keep)
        {
            StopHolding();
            SelectTarget();
        }

        UpdatePromptUI();

        // Holding E and walking on: start the next target automatically.
        if (held && !_isHolding && _current != null)
        {
            _isHolding = true;
            if (debugLog) Debug.Log("PlayerInteractor: start holding on " + _currentComp.name);
            _current.OnInteractStart(this);
        }

        if (_isHolding && _current != null)
            HoldTick();
    }

    private void HoldTick()
    {
        _current.OnInteractHeld(this, Time.deltaTime);
        GameAudio.HoldLoop(_currentComp is Ghost);
    }

    private void StopHolding()
    {
        if (!_isHolding) return;

        if (debugLog) Debug.Log("PlayerInteractor: stop holding");

        if (_currentComp != null)
            _current.OnInteractCanceled(this);

        _isHolding = false;
        GameAudio.StopHoldLoop();
    }

    private void SelectTarget()
    {
        _current = null;
        _currentComp = null;

        Vector3 origin = transform.position;
        var cols = Physics.OverlapSphere(origin, interactRange, ~0, QueryTriggerInteraction.Collide);

        float best = float.MaxValue;
        foreach (var col in cols)
        {
            if (col.transform.IsChildOf(transform)) continue;

            var interactable = col.GetComponentInParent<IInteractable>();
            if (interactable == null) continue;

            float d = Vector3.Distance(origin, col.ClosestPoint(origin));
            if (d > interactRange || d >= best) continue;
            if (!HasLineOfSight(col)) continue;

            best = d;
            _current = interactable;
            _currentComp = interactable as Component;
        }
    }

    private bool IsReachable(Component comp, float range)
    {
        var col = comp.GetComponent<Collider>();
        if (col == null) return false;

        Vector3 origin = transform.position;
        if (Vector3.Distance(origin, col.ClosestPoint(origin)) > range) return false;
        return HasLineOfSight(col);
    }

    // Only walls (static colliders) block the view. Furniture, flying objects
    // and other interactables are treated as transparent.
    private bool HasLineOfSight(Collider target)
    {
        Vector3 from = transform.position + Vector3.up * eyeOffset;
        Vector3 to = target.bounds.center;
        Vector3 delta = to - from;
        float dist = delta.magnitude;
        if (dist < 0.01f) return true;

        var hits = Physics.RaycastAll(from, delta / dist, dist, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.rigidbody != null) continue;
            if (h.collider.GetComponentInParent<IInteractable>() != null) continue;
            return false;
        }
        return true;
    }

    private void UpdatePromptUI()
    {
        if (promptText == null) return;
        promptText.text = _current != null ? _current.GetPrompt() : string.Empty;
    }
}
