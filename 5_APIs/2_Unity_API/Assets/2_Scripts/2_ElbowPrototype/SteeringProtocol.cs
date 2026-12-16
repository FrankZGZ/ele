using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One source of truth for the design, independent of serialized Inspector overrides.</summary>
public static class SteeringProtocol
{
    public const float Length = 0.25f, CursorDiameter = 0.016f;
    public const float StagingOffset = 0.02f, MarkerRadius = 0.012f;
    private static readonly float[] Widths = { 0.02f, 0.04f, 0.08f };

    public struct Trial
    {
        public float width; // available diameter for the cursor centre
        public bool push, practice;
    }

    public static List<Trial> Schedule(int participant, int stanceIndex, int block, bool practice)
    {
        var rng = new System.Random(participant * 1000 + (practice ? 900 + stanceIndex : block));
        var trials = new List<Trial>();
        // In practice both directions occur at 4 cm. Reverse the other two directions across stances.
        for (int rep = 0; rep < (practice ? 1 : 2); rep++)
            for (int i = 0; i < Widths.Length; i++)
                foreach (bool push in new[] { true, false })
                {
                    if (practice && i != 1 && push != ((i == 0) == (stanceIndex == 0))) continue;
                    trials.Add(new Trial { width = Widths[i], push = push, practice = practice });
                }
        for (int i = trials.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (trials[i], trials[j]) = (trials[j], trials[i]);
        }
        return trials;
    }

    // Reserve room for the far staging marker even when pulling. L changes placement only.
    public static float FarDepth(float length, float drop) =>
        Mathf.Sqrt(Mathf.Max(0, 0.95f * 0.95f * length * length - drop * drop)) - StagingOffset;

    public static Vector3[] Path(Vector3 shoulder, Vector3 forward, float length, float drop, bool push)
    {
        Vector3 far = shoulder + forward * FarDepth(length, drop) + Vector3.down * drop;
        Vector3 near = far - forward * Length;
        return push ? new[] { near, far } : new[] { far, near };
    }

    public readonly struct Interval
    {
        public readonly double start, end;
        public readonly float first, last;
        public readonly bool completed, timedOut;
        public Interval(double previous, double now, double entry, float timeout, bool crossed, float exit)
        {
            double span = now - previous;
            double deadline = entry + timeout;
            double finish = crossed ? previous + span * exit : double.PositiveInfinity;
            completed = finish <= deadline;
            timedOut = !completed && now >= deadline;
            start = Math.Max(previous, entry);
            end = Math.Min(now, Math.Min(deadline, finish));
            first = (float)((start - previous) / span);
            last = (float)((end - previous) / span);
        }
    }

    public readonly struct Axis
    {
        public readonly Vector3 origin, direction;
        public Axis(Vector3 start, Vector3 end)
        {
            origin = start;
            direction = (end - start).normalized;
        }

        public float Depth(Vector3 point) => Vector3.Dot(point - origin, direction);
        public float Radial(Vector3 point) => (point - origin - Depth(point) * direction).magnitude;

        // Forward crossings only. Interpolate on the same segment for both time and position.
        public bool Crossing(Vector3 a, Vector3 b, float plane, out float fraction)
        {
            float z0 = Depth(a), z1 = Depth(b);
            fraction = 0;
            if (!(z0 < plane && z1 >= plane)) return false;
            fraction = (plane - z0) / (z1 - z0);
            return true;
        }
    }
}
