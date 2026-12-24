using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keeps the cursor locked to the screen centre and hidden while the 3D house
/// scene is running. The pause menu suspends it (CursorLocker.SetSuspended) so the
/// mouse can be used on the menu; a left click locks it again if it ever gets released.
/// The cursor is released automatically when this object is destroyed (scene change).
/// </summary>
public class CursorLocker : MonoBehaviour
{
    public static bool Suspended { get; private set; }

    private static int _instances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Suspended = false;
        _instances = 0;
    }

    /// <summary>true = free the cursor for a menu; false = lock it again (only if a locker exists in this scene).</summary>
    public static void SetSuspended(bool suspended)
    {
        Suspended = suspended;

        if (suspended) Unlock();
        else if (_instances > 0) Lock();
    }

    /// <summary>Forget the suspended state without touching the cursor (used when leaving the scene).</summary>
    public static void ClearSuspended()
    {
        Suspended = false;
    }

    private void OnEnable()
    {
        _instances++;
        if (!Suspended) Lock();
    }

    private void OnDisable()
    {
        _instances = Mathf.Max(0, _instances - 1);
        Unlock();
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (!Suspended && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            Lock();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && !Suspended) Lock();
    }

    private static void Lock()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void Unlock()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
