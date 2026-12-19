using UnityEngine;

namespace Nullborne.Drift.Music
{
    /// <summary>Plays a song and flashes every child renderer on its beat.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class BeatLights : MonoBehaviour
    {
        const float BassHz = 150, AverageSpeed = 10;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Song song;
        [Tooltip("Use an Unlit material. Colours brighter than 1 glow through Bloom.")]
        [SerializeField] Material lightMaterial;

        /// <summary>1 on a beat, fading to 0.</summary>
        public float Level { get; private set; }

        readonly float[] spectrum = new float[1024];
        AudioSource music;
        Material glow;
        int bassBins;
        float average;

        void Awake()
        {
            music = GetComponent<AudioSource>();
            bassBins = Mathf.CeilToInt(BassHz * 2 * spectrum.Length / AudioSettings.outputSampleRate);
            glow = new Material(lightMaterial); // a copy, so playing never changes the asset
            foreach (var light in GetComponentsInChildren<Renderer>()) light.sharedMaterial = glow;
            music.clip = song.clip;
            music.Play();
        }

        void OnDestroy() => Destroy(glow);

        void Update()
        {
            // Reads this source only, so engine and tyre sounds can't trigger the lights.
            music.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
            float bass = 0;
            for (int i = 0; i < bassBins; i++) bass += spectrum[i];

            Level *= Mathf.Exp(-song.fadeSpeed * Time.deltaTime);
            if (bass > 0.001f && bass > average * song.beatThreshold) Level = 1;
            average = Mathf.Lerp(average, bass, 1 - Mathf.Exp(-AverageSpeed * Time.deltaTime));
            // SetVector, because SetColor would gamma-convert values above 1 and blow them out.
            glow.SetVector(BaseColor, song.lightColor.linear * Mathf.Lerp(song.restGlow, song.beatGlow, Level));
        }
    }
}
