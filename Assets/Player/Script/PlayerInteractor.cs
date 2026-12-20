using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Raycasts forward each frame to find an IInteractable (DirtSpot, Ghost, ...),
/// shows its prompt and drives hold-to-complete interaction.
/// Input comes from PlayerInput (Send Messages): bind the "Clean" action in Player Actions.
/// Must sit on the same GameObject as the PlayerInput component.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Raycast")]
    public Camera cam;                     // defaults to Camera.main if left empty
    public float interactRange = 3f;

    [Header("UI (optional)")]
    public TextMeshProUGUI promptText;

    private IInteractable _current;
    private bool _isHolding;

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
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
        if (cam == null) return null;

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, interactRange))
            return hit.collider.GetComponent<IInteractable>();

        return null;
    }

    private void UpdatePromptUI()
    {
        if (promptText == null) return;
        promptText.text = _current != null ? _current.GetPrompt() : string.Empty;
    }
}
