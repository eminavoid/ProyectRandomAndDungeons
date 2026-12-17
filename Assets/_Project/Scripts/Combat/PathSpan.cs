using System.Collections.Generic;
using UnityEngine;

namespace Dungeon.Combat
{
    public static class PathSpan
    {
        public static Vector3[] Clip(Vector3[] corners, float meters)
        {
            if (corners == null || corners.Length == 0)
                return System.Array.Empty<Vector3>();

            var left = Mathf.Max(0f, meters);
            var points = new List<Vector3>(corners.Length) { corners[0] };
            for (var i = 1; i < corners.Length; i++)
            {
                var from = corners[i - 1];
                var to = corners[i];
                var span = Vector3.Distance(from, to);
                if (left <= span || i == corners.Length - 1)
                {
                    if (span <= 0.0001f)
                        points.Add(to);
                    else
                    {
                        var t = span <= left ? 1f : left / span;
                        points.Add(Vector3.Lerp(from, to, t));
                    }

                    break;
                }

                points.Add(to);
                left -= span;
            }

            return points.ToArray();
        }

        public static float Length(Vector3[] points)
        {
            if (points == null || points.Length < 2)
                return 0f;

            var length = 0f;
            for (var i = 1; i < points.Length; i++)
                length += Vector3.Distance(points[i - 1], points[i]);
            return length;
        }
    }
}
