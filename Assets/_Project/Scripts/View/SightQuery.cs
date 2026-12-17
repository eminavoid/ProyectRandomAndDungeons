using UnityEngine;

namespace Dungeon.View
{
    public static class SightQuery
    {
        public const float Chest = 1.2f;

        static readonly RaycastHit[] Hits = new RaycastHit[16];

        public static bool Reaches(Vector3 fromFeet, Vector3 toFeet, float meters)
        {
            if (meters <= 0f)
                return false;

            var from = fromFeet + Vector3.up * Chest;
            var flat = new Vector3(toFeet.x - fromFeet.x, 0f, toFeet.z - fromFeet.z);
            var distance = flat.magnitude;
            if (distance > meters)
                return false;
            if (distance < 0.05f)
                return true;

            return !Blocked(from, from + flat.normalized * distance);
        }

        public static bool Blocked(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            var distance = delta.magnitude;
            if (distance < 0.05f)
                return false;

            var count = Physics.RaycastNonAlloc(
                from,
                delta / distance,
                Hits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            if (count == Hits.Length)
                return true;

            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (collider != null && collider.GetComponent<BlocksSight>() != null)
                    return true;
            }

            return false;
        }

        public static float ClearDistance(Vector3 from, Vector3 direction, float meters)
        {
            if (meters <= 0.05f)
                return 0f;

            var distance = direction.magnitude;
            if (distance < 0.0001f)
                return 0f;

            var count = Physics.RaycastNonAlloc(
                from,
                direction / distance,
                Hits,
                meters,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            var best = count == Hits.Length ? 0f : meters;
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.collider == null || hit.collider.GetComponent<BlocksSight>() == null)
                    continue;
                if (hit.distance < best)
                    best = hit.distance;
            }

            return best;
        }
    }
}
