using UnityEngine;

/// <summary>
/// A ghost the player banishes by holding "interact" on it long enough.
/// Bobs up and down slightly so it reads as supernatural rather than a
/// static prop, even with a plain primitive sphere standing in for art.
/// </summary>
public class Ghost : MonoBehaviour, IInteractable
{
    public float exorciseDuration = 3f;
    public float bobHeight = 0.2f;
    public float bobSpeed = 1.5f;

    private float _progress;
    private HouseConditionTracker _tracker;
    private Vector3 _basePosition;

    public void Init(HouseConditionTracker tracker)
    {
        _tracker = tracker;
        _tracker.RegisterGhost();
        _basePosition = transform.localPosition;
    }

    void Update()
    {
        float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.localPosition = _basePosition + new Vector3(0f, yOffset, 0f);
    }

    public string GetPrompt() => "Удерживайте E, чтобы изгнать призрака";

    public void OnInteractStart(PlayerInteractor interactor) { }

    public void OnInteractHeld(PlayerInteractor interactor, float deltaTime)
    {
        _progress += deltaTime;
        if (_progress < exorciseDuration) return;

        _tracker.ReportGhostExorcised();
        Destroy(gameObject);
    }

    public void OnInteractCanceled(PlayerInteractor interactor) { }
}
