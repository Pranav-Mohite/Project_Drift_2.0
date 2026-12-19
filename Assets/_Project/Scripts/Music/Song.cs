using UnityEngine;

namespace Nullborne.Drift.Music
{
    [CreateAssetMenu(menuName = "Drift/Song")]
    public class Song : ScriptableObject
    {
        public AudioClip clip;
        public Color lightColor = new Color(1f, 0.1f, 0.6f);
        [Tooltip("How much louder than its recent average the bass must get to count as a beat.")]
        [Min(1)] public float beatThreshold = 1.3f;
        [Tooltip("Glow between beats, and at the top of a beat.")]
        [Min(0)] public float restGlow = 0.2f, beatGlow = 5f;
        [Tooltip("How fast the lights fade after a beat.")]
        [Min(0)] public float fadeSpeed = 8f;
    }
}
