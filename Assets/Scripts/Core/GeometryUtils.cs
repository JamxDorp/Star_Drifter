using UnityEngine;

namespace StarDrifter.Core
{
    /// <summary>
    /// Pure 2D computational geometry utilities for link intersection and hit testing.
    /// </summary>
    public static class GeometryUtils
    {
        private const float Epsilon = 1e-5f;

        /// <summary>
        /// Signed 2D cross product (orientation) of ordered triplet (a, b, c).
        /// Positive = counter-clockwise, negative = clockwise, ~0 = collinear.
        /// </summary>
        public static float Orientation(Vector2 a, Vector2 b, Vector2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        /// <summary>
        /// Returns true if point p lies on closed segment [a, b].
        /// </summary>
        public static bool IsPointOnSegment(Vector2 a, Vector2 b, Vector2 p)
        {
            return p.x >= Mathf.Min(a.x, b.x) - Epsilon &&
                   p.x <= Mathf.Max(a.x, b.x) + Epsilon &&
                   p.y >= Mathf.Min(a.y, b.y) - Epsilon &&
                   p.y <= Mathf.Max(a.y, b.y) + Epsilon &&
                   Mathf.Abs(Orientation(a, b, p)) <= Epsilon;
        }

        /// <summary>
        /// Checks whether candidate link (p1->p2, star indices idP1->idP2) crosses existing link (q1->q2, idQ1->idQ2).
        /// Links sharing a single endpoint star do NOT cross unless they overlap collinearly in the same direction.
        /// </summary>
        public static bool SegmentsIntersect(
            Vector2 p1, Vector2 p2, int idP1, int idP2,
            Vector2 q1, Vector2 q2, int idQ1, int idQ2)
        {
            if (idP1 == idQ1 || idP1 == idQ2 || idP2 == idQ1 || idP2 == idQ2)
            {
                // Identical endpoints or shared single endpoint: only reject collinear same-ray overlap.
                Vector2 shared;
                Vector2 endA;
                Vector2 endB;

                if (idP1 == idQ1)
                {
                    shared = p1; endA = p2; endB = q2;
                }
                else if (idP1 == idQ2)
                {
                    shared = p1; endA = p2; endB = q1;
                }
                else if (idP2 == idQ1)
                {
                    shared = p2; endA = p1; endB = q2;
                }
                else
                {
                    shared = p2; endA = p1; endB = q1;
                }

                if (Mathf.Abs(Orientation(shared, endA, endB)) <= Epsilon)
                {
                    float dot = Vector2.Dot(endA - shared, endB - shared);
                    if (dot > Epsilon)
                    {
                        return true;
                    }
                }

                return false;
            }

            float o1 = Orientation(p1, p2, q1);
            float o2 = Orientation(p1, p2, q2);
            float o3 = Orientation(q1, q2, p1);
            float o4 = Orientation(q1, q2, p2);

            bool straddlesP = (o1 > Epsilon && o2 < -Epsilon) || (o1 < -Epsilon && o2 > Epsilon);
            bool straddlesQ = (o3 > Epsilon && o4 < -Epsilon) || (o3 < -Epsilon && o4 > Epsilon);
            if (straddlesP && straddlesQ)
            {
                return true;
            }

            if (Mathf.Abs(o1) <= Epsilon && IsPointOnSegment(p1, p2, q1)) return true;
            if (Mathf.Abs(o2) <= Epsilon && IsPointOnSegment(p1, p2, q2)) return true;
            if (Mathf.Abs(o3) <= Epsilon && IsPointOnSegment(q1, q2, p1)) return true;
            if (Mathf.Abs(o4) <= Epsilon && IsPointOnSegment(q1, q2, p2)) return true;

            return false;
        }

        /// <summary>
        /// Shortest Euclidean distance from a point to line segment [a, b].
        /// </summary>
        public static float DistancePointToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= Epsilon)
            {
                return Vector2.Distance(point, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lenSq);
            Vector2 projection = a + ab * t;
            return Vector2.Distance(point, projection);
        }

        /// <summary>
        /// Returns true if point lies strictly closer than radius to the interior of segment [a, b].
        /// </summary>
        public static bool DoesSegmentPassThroughPoint(Vector2 point, Vector2 a, Vector2 b, float radius)
        {
            return DistancePointToSegment(point, a, b) < radius;
        }
    }
}
