using UnityEngine;

/// <summary>
/// Created automatically at startup (no scene setup needed). Flushes pending
/// changes to disk shortly after they happen and whenever the game is
/// closed, paused or loses focus.
/// </summary>
public class SaveRunner : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        var go = new GameObject("SaveRunner");
        DontDestroyOnLoad(go);
        go.AddComponent<SaveRunner>();
    }

    private void Update()
    {
        SaveSystem.SaveIfDue();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.SaveIfDirty();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) SaveSystem.SaveIfDirty();
    }

    private void OnApplicationQuit()
    {
        SaveSystem.SaveIfDirty();
    }
}
