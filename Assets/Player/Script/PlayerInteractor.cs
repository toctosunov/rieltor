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
    public Component HeldTarget => _isHolding ? _currentComp : null;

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
        bool held = !Workshop.Building && !Moving.Holding && !Workshop.Blocked && !Workshop.Finishing && !PauseMenu.IsPaused && !LobbyChat.Typing && CleanHeld;
        if (!held) StopHolding();

        // Keep the current target while holding as long as it stays reachable.
        bool keep = _isHolding && _currentComp != null && CanHold(_currentComp, transform.position);

        if (!keep)
        {
            StopHolding();
            SelectTarget();
        }

        if(_currentComp is DirtSpot dirt && !Workshop.CanUse(dirt.Tool)){
            held=false;StopHolding();
        }
        UpdatePromptUI();

        // Holding E and walking on: start the next target automatically.
        if (held && !_isHolding && _current != null)
        {
            _isHolding = true;
            if (debugLog) Debug.Log("PlayerInteractor: start holding on " + _currentComp.name);
            if(!SteamHouse.Guest)_current.OnInteractStart(this);
        }

        if (_isHolding && _current != null)
            HoldTick();
    }

    private void HoldTick()
    {
        if(!SteamHouse.Guest)_current.OnInteractHeld(this, Time.deltaTime*(_currentComp is DirtSpot?Workshop.Rate:1));
        if(_currentComp is Ghost)GameAudio.HoldLoop(true);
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
            if (d > interactRange) continue;
            if(interactable is DirtSpot dirt && !Reach(dirt,origin))continue;
            if(interactable is DirtSpot spot && !Workshop.CanUse(spot.Tool))d+=interactRange+1;
            if(d>=best)continue;
            if (!HasLineOfSight(col,origin)) continue;

            best = d;
            _current = interactable;
            _currentComp = interactable as Component;
        }
    }

    static bool Reach(DirtSpot spot,Vector3 origin){
        var d=Vector3.ProjectOnPlane(origin-spot.transform.position,Vector3.up);
        float range=spot.Tool is 1 or 2 or 3?1.38f:1.04f;
        return d.sqrMagnitude<=range*range;
    }
    public bool CanHold(Component comp, Vector3 origin)
    {
        var col = comp.GetComponent<Collider>();
        if (col == null) return false;

        if (!col.enabled || !col.gameObject.activeInHierarchy || Vector3.Distance(origin, col.ClosestPoint(origin)) > interactRange + holdRangeBonus) return false;
        if(comp is DirtSpot dirt && !Reach(dirt,origin))return false;
        return HasLineOfSight(col,origin);
    }

    // Only walls (static colliders) block the view. Furniture, flying objects
    // and other interactables are treated as transparent.
    private bool HasLineOfSight(Collider target,Vector3 origin)
    {
        Vector3 from = origin + Vector3.up * eyeOffset;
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
        promptText.text = Workshop.Building || Workshop.Blocked || Workshop.Finishing ? "" : _current != null ? _current.GetPrompt() : string.Empty;
    }
}
