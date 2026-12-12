using System;
using System.Collections.Generic;
using System.IO;
using SimpleJSON;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

public class PlayerPrefs : MonoBehaviour
{
    // Minimum real time between disk writes while values keep changing (e.g. dragging a slider).
    const float FlushInterval = 1f;

    static string savePath
    {
        get
        {
            return Path.Combine(Application.persistentDataPath, "PlayerPrefs.json");
        }
    }

    static string tempPath { get { return savePath + ".tmp"; } }

    static string backupPath { get { return savePath + ".bak"; } }

    public static Dictionary<string, string> strings = new Dictionary<string, string>();
    public static Dictionary<string, int> ints = new Dictionary<string, int>();
    public static Dictionary<string, float> floats = new Dictionary<string, float>();

    static bool s_Loaded;
    static bool s_Dirty;
    static float s_LastFlushTime = -FlushInterval;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void OnGameStart()
    {
        EnsureLoaded();
        DontDestroyOnLoad(new GameObject("Player Prefs", typeof(PlayerPrefs)));
    }

    // Values are read lazily so scripts that run before OnGameStart (Awake in the first scene)
    // still see the saved data instead of defaults.
    static void EnsureLoaded()
    {
        if (s_Loaded) return;
        s_Loaded = true;
        LoadFromDisk();
    }

    void Update()
    {
        if (s_Dirty && Time.unscaledTime - s_LastFlushTime >= FlushInterval)
        {
            SaveReal();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && s_Dirty) SaveReal();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && s_Dirty) SaveReal();
    }

    void OnApplicationQuit()
    {
        SaveReal();
    }

    public static void SetString(string key, string value)
    {
        EnsureLoaded();
        strings[key] = value;
        Save();
    }

    public static string GetString(string key, string defaultValue = "")
    {
        EnsureLoaded();
        string value;
        return strings.TryGetValue(key, out value) ? value : defaultValue;
    }

    public static void SetInt(string key, int value)
    {
        EnsureLoaded();
        ints[key] = value;
        Save();
    }

    public static int GetInt(string key, int defaultValue = 0)
    {
        EnsureLoaded();
        int value;
        return ints.TryGetValue(key, out value) ? value : defaultValue;
    }

    public static void SetFloat(string key, float value)
    {
        EnsureLoaded();
        floats[key] = value;
        Save();
    }

    public static float GetFloat(string key, float defaultValue = 0)
    {
        EnsureLoaded();
        float value;
        return floats.TryGetValue(key, out value) ? value : defaultValue;
    }

    // Marks the data for writing; the PlayerPrefs object writes it to disk within FlushInterval,
    // so progress survives a crash or forced close instead of only being written on quit.
    public static void Save()
    {
        s_Dirty = true;
    }

    public static void SaveReal()
    {
        if (!s_Loaded) return;
        try
        {
            SavePath(savePath);
            s_Dirty = false;
        }
        catch (Exception e)
        {
            Debug.LogError("PlayerPrefs: failed to save " + savePath + ": " + e);
        }
        s_LastFlushTime = Time.unscaledTime;
    }

    public static void SavePath(string path)
    {
#if UNITY_EDITOR
        if (PlayerPrefsEditor.lockFile) return;
#endif
        JSONObject jsonStrings = new JSONObject();
        JSONObject jsonInts = new JSONObject();
        JSONObject jsonFloats = new JSONObject();

        foreach (var v in strings) jsonStrings[v.Key] = v.Value;
        foreach (var v in ints) jsonInts[v.Key] = v.Value;
        foreach (var v in floats) jsonFloats[v.Key] = v.Value;

        JSONObject output = new JSONObject();

        output["strings"] = jsonStrings;
        output["ints"] = jsonInts;
        output["floats"] = jsonFloats;

        string text = output.ToString(1);

        if (path != savePath)
        {
            File.WriteAllText(path, text);
            return;
        }

        // Write to a temp file first and swap it in, so a crash mid-write never leaves a
        // truncated save. The previous save is kept as PlayerPrefs.json.bak.
        File.WriteAllText(tempPath, text);
        if (!File.Exists(savePath))
        {
            File.Move(tempPath, savePath);
            return;
        }
        try
        {
            File.Replace(tempPath, savePath, backupPath);
        }
        catch (Exception)
        {
            File.Copy(savePath, backupPath, true);
            File.Delete(savePath);
            File.Move(tempPath, savePath);
        }
    }

    public static void Load()
    {
        s_Loaded = true;
        LoadFromDisk();
    }

    static void LoadFromDisk()
    {
        bool mainExists = File.Exists(savePath);
        if (mainExists && TryLoad(savePath)) return;

        // The main file is missing or unreadable: fall back to the previous save, then to an
        // unfinished temp write, before giving up.
        bool loaded = TryLoad(backupPath) || TryLoad(tempPath);

        if (mainExists)
        {
            // Never let the next save overwrite a file we failed to read.
            string corruptPath = Path.Combine(Application.persistentDataPath, "PlayerPrefs.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            try
            {
                File.Copy(savePath, corruptPath, true);
            }
            catch (Exception e)
            {
                Debug.LogError("PlayerPrefs: could not preserve unreadable save: " + e);
            }
            Debug.LogError("PlayerPrefs: " + savePath + " could not be read and was copied to " + corruptPath + (loaded ? "; restored the previous save." : "; no backup could be read."));
        }

        if (loaded) Save();
    }

    static bool TryLoad(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;

            string text = File.ReadAllText(path);
            if (!text.TrimEnd().EndsWith("}")) return false;

            JSONNode index = JSON.Parse(text);
            if (index == null || !index.IsObject) return false;

            JSONNode jsonStrings = index["strings"];
            JSONNode jsonInts = index["ints"];
            JSONNode jsonFloats = index["floats"];
            if (jsonStrings == null || jsonInts == null || jsonFloats == null) return false;

            var newStrings = new Dictionary<string, string>();
            var newInts = new Dictionary<string, int>();
            var newFloats = new Dictionary<string, float>();

            foreach (var v in jsonStrings) newStrings[v.Key] = v.Value;
            foreach (var v in jsonInts) newInts[v.Key] = v.Value;
            foreach (var v in jsonFloats) newFloats[v.Key] = v.Value;

            strings = newStrings;
            ints = newInts;
            floats = newFloats;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("PlayerPrefs: failed to read " + path + ": " + e.Message);
            return false;
        }
    }

    public static void DeleteKey(string key)
    {
        EnsureLoaded();
        if (strings.ContainsKey(key)) strings.Remove(key);
        if (ints.ContainsKey(key)) ints.Remove(key);
        if (floats.ContainsKey(key)) floats.Remove(key);

        Save();
    }

    public static bool HasKey(string key)
    {
        EnsureLoaded();
        return strings.ContainsKey(key) || ints.ContainsKey(key) || floats.ContainsKey(key);
    }
}

#if UNITY_EDITOR
public class PlayerPrefsEditor : EditorWindow
{
    public static bool lockFile
    {
        get
        {
            return EditorPrefs.GetBool("PlayerPrefsEditor.lockFile", false);
        }
        private set
        {
            EditorPrefs.SetBool("PlayerPrefsEditor.lockFile", value);
        }
    }

    [MenuItem("Tools/Player Prefs")]
    static void GetMe()
    {
        EditorWindow.GetWindow<PlayerPrefsEditor>();
    }

    void OnGUI()
    {
        lockFile = EditorGUILayout.ToggleLeft("Lock file from saving", lockFile);

        if (!EditorApplication.isPlaying) return;

        if (GUILayout.Button("Force Load")) PlayerPrefs.Load();

        if (lockFile) return;

        if (GUILayout.Button("Save to file")) PlayerPrefs.SaveReal();

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Save Snapshot"))
        {
            string path = "PlayerPrefs_Snapshot_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss") + ".json";

            PlayerPrefs.SavePath(Path.Combine(Application.persistentDataPath, path));
        }
    }
}
#endif