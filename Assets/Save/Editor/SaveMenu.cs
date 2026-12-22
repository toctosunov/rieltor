#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Editor shortcuts for testing saves: Tools -> Save.</summary>
public static class SaveMenu
{
    [MenuItem("Tools/Save/Open Save Folder")]
    private static void OpenFolder()
    {
        string path = SaveSystem.SavePath;
        if (File.Exists(path)) EditorUtility.RevealInFinder(path);
        else EditorUtility.RevealInFinder(Application.persistentDataPath);
    }

    [MenuItem("Tools/Save/Delete Save")]
    private static void DeleteSave()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Delete Save", "Stop Play Mode first.", "OK");
            return;
        }

        if (EditorUtility.DisplayDialog("Delete Save", "Delete save.json (and its backup)? This cannot be undone.", "Delete", "Cancel"))
            SaveSystem.DeleteSave();
    }
}
#endif
