using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Small helpers shared by the main menu and the pause menu.</summary>
public static class GameFlow
{
    /// <summary>Makes sure nothing is left paused (time, audio) - call before leaving a scene.</summary>
    public static void ResetPause()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    /// <summary>Loads a scene after a short real-time delay, so the click sound isn't cut off.</summary>
    public static IEnumerator LoadSceneRoutine(string sceneName, float delay = 0.12f)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"GameFlow: scene '{sceneName}' is not in File > Build Profiles (Build Settings) or the name is wrong.");
            yield break;
        }

        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene(sceneName);
    }

    public static void QuitGame()
    {
        SaveSystem.SaveIfDirty();
        GameSettings.Save();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
