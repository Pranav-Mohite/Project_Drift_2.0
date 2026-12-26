using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Nullborne.Drift.Race
{
    /// <summary>A finished level and its best time. The seed and road width rebuild the level, the scene sets the time of day.</summary>
    [Serializable]
    public class LevelTime
    {
        public long seed;
        public string scene;
        public float width;
        public float seconds;
    }

    /// <summary>Finished levels, last driven first. Saved as JSON.</summary>
    [Serializable]
    public class LevelTimes
    {
        const float OldWidth = 16; // every road, before the width was saved

        public List<LevelTime> levels = new List<LevelTime>();

        public static string DefaultFile => Path.Combine(Application.persistentDataPath, "level-times.json");

        public static LevelTimes Load(string file)
        {
            if (!File.Exists(file)) return new LevelTimes();
            try
            {
                var times = JsonUtility.FromJson<LevelTimes>(File.ReadAllText(file));
                if (times?.levels != null)
                {
                    foreach (var level in times.levels) if (level.width == 0) level.width = OldWidth;
                    return times;
                }
            }
            catch (ArgumentException) { }
            Debug.LogWarning($"Could not read {file}. It is kept as .broken and a new list is started.");
            File.Copy(file, file + ".broken", true);
            return new LevelTimes();
        }

        public LevelTime Find(long seed, string scene, float width) => levels.Find(l => l.seed == seed && l.scene == scene && l.width == width);

        /// <summary>Keeps the faster time. True if this run is the new best.</summary>
        public bool Add(long seed, string scene, float width, float seconds)
        {
            var level = Find(seed, scene, width);
            bool best = level == null || seconds < level.seconds;
            levels.Remove(level);
            levels.Insert(0, new LevelTime { seed = seed, scene = scene, width = width, seconds = best ? seconds : level.seconds });
            return best;
        }

        public void Save(string file)
        {
            string fresh = file + ".new"; // so a crash while writing can't lose the old times
            File.WriteAllText(fresh, JsonUtility.ToJson(this, true));
            if (File.Exists(file)) File.Replace(fresh, file, null);
            else File.Move(fresh, file);
        }

        public static string Format(float seconds)
        {
            int hundredths = Mathf.FloorToInt(seconds * 100);
            return $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}";
        }
    }
}
