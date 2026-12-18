using System.Collections.Generic;
using UnityEngine;

namespace Dungeon.View
{
    public sealed class LightSource : MonoBehaviour
    {
        public const int RayCount = 144;

        [SerializeField] private float brightMeters = 6f;
        [SerializeField] private float dimMeters = 12f;

        private static readonly List<LightSource> Sources = new List<LightSource>();

        private float[] rays;

        public static IEnumerable<LightSource> All => Sources;
        public float BrightMeters => brightMeters;
        public float DimMeters => dimMeters;

        private void OnEnable()
        {
            if (!Sources.Contains(this))
                Sources.Add(this);
        }

        private void OnDisable()
        {
            Sources.Remove(this);
        }

        public void SetRadii(float bright, float dim)
        {
            brightMeters = bright;
            dimMeters = Mathf.Max(dim, bright);
            rays = null;
        }

        public void Cast()
        {
            if (rays == null || rays.Length != RayCount)
                rays = new float[RayCount];

            var origin = transform.position + Vector3.up * SightQuery.Chest;
            for (var i = 0; i < RayCount; i++)
            {
                var u = (i + 0.5f) / RayCount;
                var angle = u * Mathf.PI * 2f - Mathf.PI;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                rays[i] = SightQuery.ClearDistance(origin, direction, dimMeters);
            }
        }

        public float ClearToward(Vector3 world)
        {
            if (rays == null)
                Cast();

            var flat = new Vector3(world.x - transform.position.x, 0f, world.z - transform.position.z);
            if (flat.magnitude < 0.0001f)
                return dimMeters;

            var angle = Mathf.Atan2(flat.z, flat.x);
            var u = angle / (Mathf.PI * 2f) + 0.5f;
            var index = u * RayCount - 0.5f;
            var lower = Mathf.FloorToInt(index);
            var fraction = index - lower;
            return Mathf.Lerp(rays[Wrap(lower)], rays[Wrap(lower + 1)], Mathf.Clamp01(fraction));
        }

        public void WriteRays(byte[] target, int row)
        {
            if (rays == null)
                Cast();

            var scale = dimMeters > 0.01f ? dimMeters : 1f;
            var offset = row * RayCount;
            for (var i = 0; i < RayCount; i++)
                target[offset + i] = (byte)Mathf.Clamp(Mathf.RoundToInt(rays[i] / scale * 255f), 0, 255);
        }

        private static int Wrap(int index)
        {
            var wrapped = index % RayCount;
            return wrapped < 0 ? wrapped + RayCount : wrapped;
        }
    }
}
