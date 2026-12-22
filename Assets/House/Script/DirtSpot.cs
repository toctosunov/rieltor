using UnityEngine;

/// <summary>
/// One piece of mess the player can clean by holding "interact" on it.
/// Progress is kept even if the player lets go and comes back later -
/// only a fully-held duration without ever starting over is NOT required,
/// which feels less punishing for a cleaning game than forcing a redo.
/// </summary>
public class DirtSpot : MonoBehaviour, IInteractable
{
    public float cleanDuration = 2f;

    private float _progress;
    private HouseConditionTracker _tracker;
    private int _index = -1;

    public void Init(HouseConditionTracker tracker, int index = -1)
    {
        _tracker = tracker;
        _index = index;
        _tracker.RegisterDirt();
    }

    public string GetPrompt() => "Удерживайте E, чтобы убрать";

    public void OnInteractStart(PlayerInteractor interactor) { }

    public void OnInteractHeld(PlayerInteractor interactor, float deltaTime)
    {
        _progress += deltaTime;
        if (_progress < cleanDuration) return;

        GameAudio.PlayDirtCleaned(transform.position);
        _tracker.ReportDirtCleaned(_index);
        Destroy(gameObject);
    }

    public void OnInteractCanceled(PlayerInteractor interactor) { }
}
