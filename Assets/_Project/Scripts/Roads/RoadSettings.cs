using UnityEngine;

namespace Nullborne.Drift.Roads
{
    [CreateAssetMenu(menuName = "Drift/Road Settings")]
    public class RoadSettings : ScriptableObject
    {
        [Header("Width (metres)")]
        [Min(6)] public float width = 20;
        [Min(6)] public float minWidth = 10, maxWidth = 30;

        [Header("Route")]
        [Tooltip("How steeply the long runs go down. 0.05 = 5%.")]
        [Range(0.03f, 0.12f)] public float slope = 0.038f;
        [Range(0.05f, 0.2f)] public float steepestSlope = 0.12f;
        [Tooltip("Radius at the middle of the road. A hairpin is twice this wide.")]
        [Min(10)] public float minHairpinRadius = 23, maxHairpinRadius = 29;
        [Tooltip("Tightest corner that isn't a hairpin.")]
        [Min(10)] public float minCornerRadius = 32;
        [Tooltip("Length of the runs between groups of hairpins, in metres. A group starts where the hill gets steep.")]
        [Min(50)] public float minLeg = 350, maxLeg = 900;
        [Tooltip("Hairpins in one group.")]
        [Min(1)] public int minGroup = 2, maxGroup = 5;
        [Tooltip("Length of the short runs inside a group, in metres.")]
        [Min(40)] public float minGroupLeg = 70, maxGroupLeg = 200;
        [Tooltip("Routes further than this above or below the natural ground are rejected, in metres.")]
        [Min(5)] public float maxCut = 25;
        [Range(0.03f, 0.12f)] public float groupSlope = 0.06f;
        [Tooltip("Uneven wandering on top of following the hillside, in degrees.")]
        [Range(0, 60)] public float wander = 9;
        [Min(500)] public float minLength = 4300, maxLength = 7000;

        [Header("Longest road (length slider at full, winds around the whole mountain)")]
        [Range(0.005f, 0.12f)] public float longSlope = 0.005f;
        [Range(0.005f, 0.12f)] public float longGroupSlope = 0.02f;
        [Min(50)] public float longMinLeg = 1800, longMaxLeg = 5000;
        [Min(500)] public float longMinLength = 8500, longMaxLength = 20000;

        [Header("Ends")]
        [Tooltip("Radius of the turning circle at the start and the finish, in metres.")]
        [Min(16)] public float turnaroundRadius = 28;

        [Header("Ground and guardrails (metres)")]
        [Tooltip("How far beside the road the hillside is reshaped.")]
        [Min(5)] public float groundBlend = 35;
        [Min(0.2f)] public float railHeight = 0.9f;
        [Tooltip("Height of the invisible wall above the rail that keeps the car on the road.")]
        [Min(1)] public float wallHeight = 4;

        /// <summary>A temporary copy for a road between normal (0) and longest (1). Destroy it after use.</summary>
        public RoadSettings ForLength(float amount)
        {
            var s = Instantiate(this);
            s.name = name;
            s.slope = Mathf.Lerp(slope, longSlope, amount);
            s.groupSlope = Mathf.Lerp(groupSlope, longGroupSlope, amount);
            s.minLeg = Mathf.Lerp(minLeg, longMinLeg, amount);
            s.maxLeg = Mathf.Lerp(maxLeg, longMaxLeg, amount);
            s.minLength = Mathf.Lerp(minLength, longMinLength, amount);
            s.maxLength = Mathf.Lerp(maxLength, longMaxLength, amount);
            return s;
        }
    }
}
