using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Aims from the camera to find an IInteractable (DirtSpot, Ghost, ...),
/// shows its prompt and drives hold-to-complete interaction.
/// Input comes from PlayerInput (Send Messages): bind the "Clean" action in Player Actions.
/// Must sit on the same GameObject as the PlayerInput component
/// (HouseSceneEntry adds it automatically if the player doesn't have it).
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Raycast")]
    public Camera cam;                     // defaults to Camera.main if left empty
    [Tooltip("Max distance from the PLAYER to the target (not from the camera).")]
    public float interactRange = 3.5f;
    [Tooltip("Thickness of the aiming ray; makes small objects (dirt) easier to hit.")]
    public float aimRadius = 0.25f;

    [Header("UI (optional)")]
    public TextMeshProUGUI promptText;     // created automatically if left empty

    private IInteractable _current;
    private bool _isHolding;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;

        if (promptText == null)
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

    // Input System (PlayerInput -> Send Messages)

    public void OnClean(InputValue value)
    {
        if (value.isPressed)
        {
            if (_current == null) return;

            _isHolding = true;
            _current.OnInteractStart(this);
        }
        else if (_isHolding)
        {
            _current?.OnInteractCanceled(this);
            _isHolding = false;
        }
    }

    // Logic

    private void Update()
    {
        var target = Raycast();

        // The player looked away while holding -> cancel,
        // a new press is needed to start again.
        if (_isHolding && target != _current)
        {
            _current?.OnInteractCanceled(this);
            _isHolding = false;
        }

        _current = target;
        UpdatePromptUI();

        if (_isHolding && _current != null)
            _current.OnInteractHeld(this, Time.deltaTime);
    }

    private IInteractable Raycast()
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return null;
        }

        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;

        // The camera orbits BEHIND the player, so the ray has to travel
        // past the player before it can reach anything in front of them.
        float maxDistance = Vector3.Distance(origin, transform.position) + interactRange;

        var hits = Physics.SphereCastAll(origin, aimRadius, dir, maxDistance, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            // Skip the player's own colliders (capsule + child meshes).
            if (hit.collider.transform.IsChildOf(transform)) continue;

            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null) return null; // a wall or other object blocks the view

            Vector3 closest = hit.collider.ClosestPoint(transform.position);
            return Vector3.Distance(transform.position, closest) <= interactRange ? interactable : null;
        }

        return null;
    }

    private void UpdatePromptUI()
    {
        if (promptText == null) return;
        promptText.text = _current != null ? _current.GetPrompt() : string.Empty;
    }
}
