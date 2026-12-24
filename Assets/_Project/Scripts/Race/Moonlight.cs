using UnityEngine;

namespace Nullborne.Drift.Race
{
    /// <summary>On the night level's moon: with the car's lights off it slowly gets brighter, like eyes getting used to the dark.
    /// Only the road close by shows, so driving with the lights on stays easier.</summary>
    [RequireComponent(typeof(Light))]
    public class Moonlight : MonoBehaviour
    {
        [SerializeField] CarLights car;
        [Tooltip("Moon brightness once your eyes are used to the dark. With the headlights on it is the Light's own intensity.")]
        [SerializeField] float darkIntensity = 0.15f;
        [Tooltip("Shadow strength in the dark. Below 1, the road under the trees isn't pitch black.")]
        [SerializeField, Range(0, 1)] float darkShadows = 0.35f;
        [Tooltip("How quickly the road ahead fades to black in the dark. Higher = you see less far.")]
        [SerializeField] float darkFog = 0.03f;
        [Tooltip("Seconds to get used to the dark after the headlights go off.")]
        [SerializeField] float adaptTime = 2;
        [Tooltip("Seconds to lose it again when they come on.")]
        [SerializeField] float dazzleTime = 0.3f;

        Light moon;
        float litIntensity, litShadows, litFog, dark;
        Color litFogColour;

        void Awake()
        {
            moon = GetComponent<Light>();
            litIntensity = moon.intensity;
            litShadows = moon.shadowStrength;
            litFog = RenderSettings.fogDensity;
            litFogColour = RenderSettings.fogColor;
        }

        void Update()
        {
            dark = Mathf.MoveTowards(dark, car.On ? 0 : 1, Time.deltaTime / (car.On ? dazzleTime : adaptTime));
            moon.intensity = Mathf.Lerp(litIntensity, darkIntensity, dark);
            moon.shadowStrength = Mathf.Lerp(litShadows, darkShadows, dark);
            RenderSettings.fogDensity = Mathf.Lerp(litFog, darkFog, dark);
            RenderSettings.fogColor = Color.Lerp(litFogColour, Color.black, dark);
        }
    }
}
