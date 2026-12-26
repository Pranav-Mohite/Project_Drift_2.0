using UnityEngine;

namespace Nullborne.Drift.Race
{
    /// <summary>The car's head and tail lights. The tail lights brighten while braking and leave red trails in a drift.</summary>
    public class CarLights : MonoBehaviour
    {
        [Tooltip("The car body: its 2nd and 3rd materials are the head and tail lights.")]
        [SerializeField] Renderer body;
        [Tooltip("The two beams. Switched off here: the car starts with its lights off. Empty: no light switch.")]
        [SerializeField] GameObject headlights;
        [Tooltip("Red light thrown on the road while braking.")]
        [SerializeField] Light brakeGlow;
        [SerializeField, ColorUsage(false, true)] Color tail = new Color(0.3f, 0, 0), brake = new Color(0.9f, 0.015f, 0.01f);

        [Tooltip("Turns the red streaks behind the tail lights on or off.")]
        [SerializeField] bool showTrails = true;
        [Tooltip("Red streaks behind the tail lights in a drift.")]
        [SerializeField] TrailRenderer[] tailTrails;
        [Tooltip("Seconds the streaks take to fade away after a drift.")]
        [SerializeField, Min(0.01f)] float trailFade = 1;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor");

        AnyCar car;
        MaterialPropertyBlock look, trailLook;
        float trail; // 1 in a drift, fading to 0

        public bool HasSwitch => headlights;
        public bool On => headlights && headlights.activeSelf;

        void Awake()
        {
            car = new AnyCar(this);
            look = new MaterialPropertyBlock();
            trailLook = new MaterialPropertyBlock();
            if (headlights) ShowLamps();
        }

        public void Switch()
        {
            headlights.SetActive(!headlights.activeSelf);
            ShowLamps();
        }

        void ShowLamps()
        {
            look.SetColor(Emission, Color.black);
            body.SetPropertyBlock(headlights.activeSelf ? null : look, 1);
        }

        void Update()
        {
            bool braking = car.Braking;
            brakeGlow.enabled = braking;
            look.SetColor(Emission, braking ? brake : headlights && !headlights.activeSelf ? Color.black : tail);
            body.SetPropertyBlock(look, 2);
            DrawTrails();
        }

        /// <summary>After a drift the streaks stay on the car and dim. Stopped at once, the rest would be left behind the camera.</summary>
        void DrawTrails()
        {
            const float FadeIn = 0.15f;
            bool drifting = showTrails && car.drift && car.isGrounded && car.currentSpeed > 5; // as the tyre marks
            trail = Mathf.MoveTowards(trail, drifting ? 1 : 0, Time.deltaTime / (drifting ? FadeIn : trailFade));
            foreach (var streak in tailTrails)
            {
                var colour = streak.sharedMaterial.GetColor(BaseColor);
                colour.a = trail;
                trailLook.SetColor(BaseColor, colour);
                streak.SetPropertyBlock(trailLook);
                streak.emitting = trail > 0;
            }
        }
    }
}
