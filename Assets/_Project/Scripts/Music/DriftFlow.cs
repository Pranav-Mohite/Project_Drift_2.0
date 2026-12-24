using UnityEngine;

namespace Nullborne.Drift.Music
{
    /// <summary>Drifting brings the song and its lights to life. While cruising the song is muffled and the lights are calm.</summary>
    [RequireComponent(typeof(BeatLights), typeof(AudioLowPassFilter))]
    public class DriftFlow : MonoBehaviour
    {
        const float OpenHz = 22000; // no muffling
        const float SpunOut = 100; // degrees: past this the car is going backwards

        [SerializeField] Car_Script_2 car;
        [Tooltip("Slower or straighter than this (m/s, degrees) doesn't count as drifting.")]
        [SerializeField, Min(0)] float minSpeed = 8, minAngle = 10;

        [Header("Timing, in seconds")]
        [Tooltip("From calm to full once a drift starts. Short, so it hits like a drop.")]
        [SerializeField, Min(0.01f)] float buildTime = 0.5f;
        [Tooltip("How long it stays full after a drift. The next drift within this time keeps it going.")]
        [SerializeField, Min(0)] float holdTime = 1.5f;
        [SerializeField, Min(0.01f)] float fadeTime = 2;

        [Header("While cruising")]
        [Tooltip("Lower = more muffled.")]
        [SerializeField, Range(100, OpenHz)] float calmHz = 700;
        [Tooltip("Part of the Audio Source's volume.")]
        [SerializeField, Range(0, 1)] float calmVolume = 0.6f;

        /// <summary>0 = cruising, 1 = in full flow.</summary>
        public float Flow { get; set; }

        BeatLights lights;
        AudioSource music;
        AudioLowPassFilter muffle;
        float volume, lastDrift = float.NegativeInfinity;

        void Awake()
        {
            lights = GetComponent<BeatLights>();
            music = GetComponent<AudioSource>();
            muffle = GetComponent<AudioLowPassFilter>();
            volume = music.volume;
        }

        void LateUpdate()
        {
            float angle = Mathf.Abs(car.angleOfDrift);
            bool drifting = car.drift && car.isGrounded && car.currentSpeed > minSpeed && angle > minAngle && angle < SpunOut;
            if (drifting) lastDrift = Time.time;
            if (drifting) Flow = Mathf.MoveTowards(Flow, 1, Time.deltaTime / buildTime);
            else if (Time.time - lastDrift > holdTime) Flow = Mathf.MoveTowards(Flow, 0, Time.deltaTime / fadeTime);

            muffle.cutoffFrequency = calmHz * Mathf.Pow(OpenHz / calmHz, Flow); // even steps to the ear
            music.volume = volume * Mathf.Lerp(calmVolume, 1, Flow);
            lights.Power = Flow;
        }
    }
}
