using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keeps the cursor locked to the screen centre and hidden while the 3D house
/// scene is running. Esc releases it (handy in the editor), a left click locks it again.
/// The cursor is released automatically when this object is destroyed (scene change).
/// </summary>
public class CursorLocker : MonoBehaviour
{
    private bool _userUnlocked;

    private void OnEnable()
    {
        Lock();
    }

    private void OnDisable()
    {
        Unlock();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            _userUnlocked = true;
            Unlock();
        }
        else if (_userUnlocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            _userUnlocked = false;
            Lock();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && !_userUnlocked) Lock();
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
