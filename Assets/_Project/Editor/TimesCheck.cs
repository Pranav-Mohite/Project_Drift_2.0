using System.IO;
using Nullborne.Drift.Race;
using UnityEditor;
using UnityEngine;

/// <summary>Self-check for the saved level times. Uses a temporary file, not the player's own.</summary>
public static class TimesCheck
{
    [MenuItem("Tools/Drift/Check Times")]
    public static void Run()
    {
        string file = Path.Combine(Application.temporaryCachePath, "times-check.json");
        File.Delete(file);
        int failures = 0;
        void Expect(bool ok, string what) { if (!ok) { failures++; Debug.LogError("Times: " + what); } }

        var times = LevelTimes.Load(file);
        Expect(times.Add(7, "Day", 100) && times.Add(7, "Night", 90), "a first time is the best");
        Expect(!times.Add(7, "Day", 120), "a slower time is not the best");
        times.Save(file);
        times = LevelTimes.Load(file);
        Expect(times.levels.Count == 2 && times.levels[0].scene == "Day", "one entry per level, last driven first");
        Expect(times.Find(7, "Day").seconds == 100, "a slower time keeps the old best");
        Expect(times.Add(7, "Day", 80) && times.Find(7, "Day").seconds == 80, "a faster time replaces it");
        times.Save(file);
        Expect(LevelTimes.Load(file).Find(7, "Day").seconds == 80, "saving twice works");
        times.Add(999999999999999, "Day", 70);
        times.Save(file);
        Expect(LevelTimes.Load(file).Find(999999999999999, "Day")?.seconds == 70, "a 15-digit seed is saved exactly");
        File.WriteAllText(file, "not json");
        Expect(LevelTimes.Load(file).levels.Count == 0 && File.Exists(file + ".broken"), "a broken file is kept aside");
        Expect(LevelTimes.Format(125.349f) == "2:05.34", "time format");
        File.Delete(file);
        File.Delete(file + ".broken");
        Debug.Log($"Times check: {failures} failures");
    }
}
