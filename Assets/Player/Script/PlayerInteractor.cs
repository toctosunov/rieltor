using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on the player (or its camera). Raycasts forward each frame to
/// find an IInteractable (a DirtSpot, a Ghost, ...), shows its prompt, and
/// drives hold-to-complete interaction while the player holds the key.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Raycast")]
    public Camera cam;                     // defaults to Camera.main if left empty
    public float interactRange = 3f;
    public KeyCode interactKey = KeyCode.E;

    [Header("UI (optional)")]
    public Text promptText;                // shows "Hold E to clean" etc., blank when nothing targeted

    private IInteractable _current;
    private bool _isHolding;

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        var target = Raycast();

        // If we were holding on something and the target under the
        // crosshair changed (player looked away), cancel the hold.
        if (_isHolding && target != _current)
        {
            _current?.OnInteractCanceled(this);
            _isHolding = false;
        }

        _current = target;
        UpdatePromptUI();

        if (_current == null) return;

        if (Input.GetKeyDown(interactKey))
        {
            _isHolding = true;
            _current.OnInteractStart(this);
        }
        else if (Input.GetKey(interactKey) && _isHolding)
        {
            _current.OnInteractHeld(this, Time.deltaTime);
        }

        if (Input.GetKeyUp(interactKey) && _isHolding)
        {
            _current.OnInteractCanceled(this);
            _isHolding = false;
        }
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
