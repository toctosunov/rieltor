/// <summary>
/// Anything the player can hold "interact" on: dirt to clean, a ghost to
/// banish, later maybe a damaged object to repair. PlayerInteractor finds
/// these via raycast and drives the hold-to-complete timing.
/// </summary>
public interface IInteractable
{
    string GetPrompt();
    void OnInteractStart(PlayerInteractor interactor);
    void OnInteractHeld(PlayerInteractor interactor, float deltaTime);
    void OnInteractCanceled(PlayerInteractor interactor);
}
