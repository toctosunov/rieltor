using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Reads and writes save.json in Application.persistentDataPath.
/// - Writes go to a temp file first and are swapped in, with save.json.bak kept as a backup,
///   so a crash mid-write never destroys the save.
/// - Loading falls back to the backup if save.json is missing or corrupt.
/// - Old PlayerPrefs purchases are imported once.
/// Steam Auto-Cloud only needs to point at save.json (see the notes in the commit / chat).
/// </summary>
public static class SaveSystem
{
    public const int CurrentVersion = 1;

    private const string FileName = "save.json";
    private const string LegacyPrefsKey = "PurchasedHouses";
    private const float SaveDelaySeconds = 1.5f;

    private static SaveData _data;
    private static bool _dirty;
    private static float _dirtySince;

    public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    private static string BackupPath => SavePath + ".bak";
    private static string TempPath => SavePath + ".tmp";

    public static bool IsDirty => _dirty;

    /// <summary>The loaded save (loaded on first access).</summary>
    public static SaveData Data
    {
        get
        {
            if (_data == null) _data = Load();
            return _data;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Needed when "Enter Play Mode without domain reload" is on.
        _data = null;
        _dirty = false;
    }

    public static HousePurchaseRecord FindHouse(string houseId)
    {
        return Data.houses.Find(r => r.houseId == houseId);
    }

    /// <summary>Something changed; the file is written shortly after (and always on quit / focus loss).</summary>
    public static void MarkDirty()
    {
        if (_dirty) return;
        _dirty = true;
        _dirtySince = Time.realtimeSinceStartup;
    }

    public static void SaveIfDue()
    {
        if (_dirty && Time.realtimeSinceStartup - _dirtySince > SaveDelaySeconds)
            Save();
    }

    public static void SaveIfDirty()
    {
        if (_dirty) Save();
    }

    public static void Save()
    {
        if (_data == null) return;

        _dirty = false;
        try
        {
            _data.version = Mathf.Max(_data.version, CurrentVersion);
            _data.savedAtUtc = DateTime.UtcNow.ToString("o");

            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(TempPath, JsonUtility.ToJson(_data, true));

            if (File.Exists(SavePath))
            {
                try
                {
                    File.Replace(TempPath, SavePath, BackupPath);
                }
                catch (Exception)
                {
                    // Platforms where File.Replace isn't available: copy by hand.
                    File.Copy(SavePath, BackupPath, true);
                    File.Copy(TempPath, SavePath, true);
                    File.Delete(TempPath);
                }
            }
            else
            {
                File.Move(TempPath, SavePath);
            }

            if (PlayerPrefs.HasKey(LegacyPrefsKey))
            {
                PlayerPrefs.DeleteKey(LegacyPrefsKey);
                PlayerPrefs.Save();
            }
        }
        catch (Exception e)
        {
            _dirty = true;
            _dirtySince = Time.realtimeSinceStartup;
            Debug.LogError("SaveSystem: failed to write " + SavePath + ": " + e.Message);
        }
    }

    /// <summary>Wipes the save (used by the Tools/Save/Delete Save editor menu). Do it outside play mode.</summary>
    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: failed to delete the save: " + e.Message);
        }

        PlayerPrefs.DeleteKey(LegacyPrefsKey);
        PlayerPrefs.Save();

        _data = new SaveData();
        _dirty = false;
    }

    // Loading

    private static SaveData Load()
    {
        var data = TryRead(SavePath);

        if (data == null)
        {
            data = TryRead(BackupPath);
            if (data != null)
                Debug.LogWarning("SaveSystem: save.json was missing or unreadable, restored from save.json.bak.");
        }

        if (data == null)
        {
            data = ImportLegacyPlayerPrefs();
            if (data != null) MarkDirty();   // write the imported data to the new file soon
        }

        if (data == null) data = new SaveData();

        Normalize(data);
        return data;
    }

    private static SaveData TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: could not read " + path + ": " + e.Message);
            return null;
        }
    }

    private static void Normalize(SaveData data)
    {
        if (data.houses == null) data.houses = new System.Collections.Generic.List<HousePurchaseRecord>();

        foreach (var house in data.houses)
        {
            if (house.cleanedDirt == null) house.cleanedDirt = new System.Collections.Generic.List<int>();
            if (house.exorcisedGhosts == null) house.exorcisedGhosts = new System.Collections.Generic.List<int>();
        }

        if (data.version > CurrentVersion)
            Debug.LogWarning("SaveSystem: this save was written by a newer version of the game.");

        // Place for future conversions: if (data.version < 2) { ...; data.version = 2; }
    }

    [Serializable]
    private class LegacyWrapper
    {
        public System.Collections.Generic.List<HousePurchaseRecord> records;
    }

    // Old builds kept purchases in PlayerPrefs under "PurchasedHouses".
    private static SaveData ImportLegacyPlayerPrefs()
    {
        if (!PlayerPrefs.HasKey(LegacyPrefsKey)) return null;

        try
        {
            var wrapper = JsonUtility.FromJson<LegacyWrapper>(PlayerPrefs.GetString(LegacyPrefsKey));
            if (wrapper == null || wrapper.records == null) return null;

            var data = new SaveData();
            data.houses.AddRange(wrapper.records);
            Debug.Log("SaveSystem: imported purchased houses from the old PlayerPrefs save.");
            return data;
        }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: could not import the old PlayerPrefs save: " + e.Message);
            return null;
        }
    }
}
