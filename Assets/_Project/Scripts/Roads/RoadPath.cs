using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace Nullborne.Drift.Roads
{
    /// <summary>One editable Bezier point. The handle points forward; the one behind mirrors its direction.</summary>
    [Serializable]
    public struct RoadPoint
    {
        public Vector3 position, direction;
        public float handleBack, handleForward;
    }

    public struct RoadSample
    {
        public Vector3 position, forward;
        public float distance;
        /// <summary>Level direction across the road.</summary>
        public Vector3 Right => Vector3.Cross(Vector3.up, forward).normalized;
    }

    /// <summary>The road itself: plain data. The mesh, rails and ground are all built from this.</summary>
    [Serializable]
    public class RoadPath
    {
        public List<RoadPoint> points = new List<RoadPoint>();

        public List<RoadSample> Samples(float spacing)
        {
            var samples = new List<RoadSample>();
            float distance = 0;
            for (int i = 0; i + 1 < points.Count; i++)
            {
                RoadPoint a = points[i], b = points[i + 1];
                var curve = new BezierCurve(a.position, a.position + a.direction * a.handleForward, b.position - b.direction * b.handleBack, b.position);
                int steps = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a.position, b.position) / spacing));
                for (int k = i == 0 ? 0 : 1; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    Vector3 position = CurveUtility.EvaluatePosition(curve, t), forward = CurveUtility.EvaluateTangent(curve, t);
                    if (samples.Count > 0) distance += Vector3.Distance(samples[samples.Count - 1].position, position);
                    samples.Add(new RoadSample { position = position, forward = forward.normalized, distance = distance });
                }
            }
            return samples;
        }
    }
}
