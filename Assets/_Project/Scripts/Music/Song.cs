using UnityEngine;

namespace Nullborne.Drift.Music
{
    [CreateAssetMenu(menuName = "Drift/Song")]
    public class Song : ScriptableObject
    {
        public AudioClip clip;
        public Color lightColor = new Color(1f, 0.1f, 0.6f);
        [Tooltip("The lights' colour while just cruising. Drifting turns them to Light Color.")]
        public Color calmColor = new Color(0.1f, 0.35f, 1f);
        [Tooltip("Beats per minute, for songs with a steady tempo: needs two decimals to stay in time to the end. 0 = listen for the bass instead, which misses beats.")]
        [Min(0)] public float bpm;
        [Tooltip("Seconds into the song of its first beat.")]
        public float firstBeat;
        [Tooltip("How much louder than its recent average the bass must get to count as a beat.")]
        [Min(1)] public float beatThreshold = 1.3f;
        [Tooltip("Glow between beats, and at the top of a beat.")]
        [Min(0)] public float restGlow = 0.2f, beatGlow = 5f;
        [Tooltip("How fast the lights fade after a beat.")]
        [Min(0)] public float fadeSpeed = 8f;
        [Tooltip("Worked out from the song file: the same file always gives the same mountain. Set by itself when the clip changes.")]
        public int seed;

        /// <summary>A seed from 1 to 999,999,999 for a song file.</summary>
        public static int SeedFor(byte[] file)
        {
            uint hash = 2166136261; // FNV-1a, written out because GetHashCode may differ between Unity versions
            foreach (byte b in file) hash = unchecked((hash ^ b) * 16777619);
            return (int)(hash % 999999999) + 1;
        }

#if UNITY_EDITOR
        // Saved here because a build doesn't have the original song file.
        void OnValidate()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(clip);
            int picked = System.IO.File.Exists(path) ? SeedFor(System.IO.File.ReadAllBytes(path)) : 0;
            if (picked == seed) return;
            seed = picked;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
