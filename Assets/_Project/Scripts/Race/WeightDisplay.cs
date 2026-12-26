using UnityEngine;
using UnityEngine.UIElements;

namespace Nullborne.Drift.Race
{
    /// <summary>Shows where the car's weight is: a circle over the car's outline, bottom right. Sits next to the Race Screen; the look is in Drift.uss.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class WeightDisplay : MonoBehaviour
    {
        [SerializeField] Car_Script_3 car;
        [Tooltip("1 = the true place. Higher moves the circle further, so small shifts are easier to see.")]
        [SerializeField, Range(1, 3)] float exaggerate = 1.5f;

        // Where the wheels are in Car_Silhouette.png, in % from the top left.
        const float Left = 11.6f, Right = 88.4f, Front = 19.4f, Rear = 82.2f;

        VisualElement dot;

        void Start()
        {
            var box = new VisualElement { name = "weight", pickingMode = PickingMode.Ignore };
            var outline = new VisualElement { name = "weight-car", pickingMode = PickingMode.Ignore };
            dot = new VisualElement { name = "weight-dot", pickingMode = PickingMode.Ignore };
            box.Add(outline);
            outline.Add(dot);
            GetComponent<UIDocument>().rootVisualElement.Insert(0, box); // behind the pause menu
        }

        void Update()
        {
            var place = Place(car.wheelLoads, exaggerate);
            dot.style.left = Length.Percent(place.x);
            dot.style.top = Length.Percent(place.y);
        }

        /// <summary>The middle of the weight on the outline, in % from the top left. Loads: front left, front right, rear left, rear right.</summary>
        static Vector2 Place(float[] loads, float exaggerate)
        {
            float total = loads[0] + loads[1] + loads[2] + loads[3];
            if (total <= 0) return new Vector2((Left + Right) / 2, (Front + Rear) / 2); // in the air
            float Along(float share) => Mathf.Clamp01(0.5f + (share / total - 0.5f) * exaggerate);
            return new Vector2(Mathf.Lerp(Left, Right, Along(loads[1] + loads[3])), Mathf.Lerp(Front, Rear, Along(loads[2] + loads[3])));
        }
    }
}
