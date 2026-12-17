using Dungeon.Combat;
using Dungeon.Generation;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Dungeon.View
{
    [DefaultExecutionOrder(-10)]
    public sealed class SightMemory : MonoBehaviour
    {
        const int RayCount = 144;
        const float MemoryCell = 0.25f;
        const float FallbackRadius = 12f;

        private Transform eyes;
        private float[] rayDistances = System.Array.Empty<float>();
        private byte[] rayBytes = System.Array.Empty<byte>();
        private byte[] memory = System.Array.Empty<byte>();
        private Texture2D rayTexture;
        private Texture2D memoryTexture;
        private Vector3 origin;
        private float radius = FallbackRadius;
        private int columns;
        private int rows;

        public void Bind(Transform walker)
        {
            eyes = walker;
            EnsureMap();
        }

        public bool IsVisible(Vector3 world)
        {
            return rayDistances.Length == RayCount && Inside(world, 0f);
        }

        public bool IsRevealed(Vector3 world)
        {
            if (!TryCell(world, out var ix, out var iz))
                return false;

            return memory[iz * columns + ix] != 0;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void OnDestroy()
        {
            if (rayTexture != null)
                Destroy(rayTexture);
            if (memoryTexture != null)
                Destroy(memoryTexture);
        }

        private void Refresh()
        {
            if (eyes == null)
                return;

            EnsureMap();
            origin = eyes.position;
            radius = Radius();
            Cast();
            Stamp();
            Publish();
        }

        private void Cast()
        {
            var eye = origin + Vector3.up * SightQuery.Chest;
            for (var i = 0; i < RayCount; i++)
            {
                var u = (i + 0.5f) / RayCount;
                var angle = u * Mathf.PI * 2f - Mathf.PI;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                rayDistances[i] = SightQuery.ClearDistance(eye, direction, radius);
            }
        }

        private void Stamp()
        {
            var minX = Mathf.Max(0, Mathf.FloorToInt((origin.x - radius) / MemoryCell));
            var maxX = Mathf.Min(columns - 1, Mathf.FloorToInt((origin.x + radius) / MemoryCell));
            var minZ = Mathf.Max(0, Mathf.FloorToInt((origin.z - radius) / MemoryCell));
            var maxZ = Mathf.Min(rows - 1, Mathf.FloorToInt((origin.z + radius) / MemoryCell));
            for (var iz = minZ; iz <= maxZ; iz++)
            {
                for (var ix = minX; ix <= maxX; ix++)
                {
                    var center = new Vector3((ix + 0.5f) * MemoryCell, origin.y, (iz + 0.5f) * MemoryCell);
                    if (!Inside(center, MemoryCell * 0.5f))
                        continue;

                    memory[iz * columns + ix] = 255;
                }
            }
        }

        private bool Inside(Vector3 world, float extra)
        {
            var flat = new Vector2(world.x - origin.x, world.z - origin.z);
            var distance = flat.magnitude;
            return distance <= WallAt(flat) + 0.02f && distance <= radius + extra;
        }

        private float WallAt(Vector2 flat)
        {
            if (flat.sqrMagnitude < 0.0001f)
                return radius;

            var angle = Mathf.Atan2(flat.y, flat.x);
            var u = angle / (Mathf.PI * 2f) + 0.5f;
            var index = u * RayCount - 0.5f;
            var slot = Mathf.FloorToInt(index);
            var fraction = index - slot;
            var a = rayDistances[Mod(slot)];
            var b = rayDistances[Mod(slot + 1)];
            return Mathf.Lerp(a, b, fraction);
        }

        private static int Mod(int value)
        {
            var wrapped = value % RayCount;
            return wrapped < 0 ? wrapped + RayCount : wrapped;
        }

        private float Radius()
        {
            var combatant = eyes.GetComponent<Combatant>();
            if (combatant != null && combatant.Profile != null && combatant.Profile.SenseMeters > 0f)
                return combatant.Profile.SenseMeters;

            return FallbackRadius;
        }

        private bool TryCell(Vector3 world, out int ix, out int iz)
        {
            ix = Mathf.FloorToInt(world.x / MemoryCell);
            iz = Mathf.FloorToInt(world.z / MemoryCell);
            return ix >= 0 && iz >= 0 && ix < columns && iz < rows;
        }

        private void EnsureMap()
        {
            var width = WfcLayout.Width * WfcLayout.CellSize;
            var depth = WfcLayout.Height * WfcLayout.CellSize;
            var nextColumns = Mathf.CeilToInt(width / MemoryCell);
            var nextRows = Mathf.CeilToInt(depth / MemoryCell);
            if (memoryTexture != null && rayTexture != null
                && nextColumns == columns && nextRows == rows
                && rayDistances.Length == RayCount && rayBytes.Length == RayCount
                && memory.Length == columns * rows)
                return;

            columns = nextColumns;
            rows = nextRows;
            rayDistances = new float[RayCount];
            rayBytes = new byte[RayCount];
            memory = new byte[columns * rows];
            if (rayTexture != null)
                Destroy(rayTexture);
            if (memoryTexture != null)
                Destroy(memoryTexture);

            rayTexture = new Texture2D(RayCount, 1, GraphicsFormat.R8_UNorm, TextureCreationFlags.None)
            {
                name = "SightRays",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            memoryTexture = new Texture2D(columns, rows, GraphicsFormat.R8_UNorm, TextureCreationFlags.None)
            {
                name = "SightMemory",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private void Publish()
        {
            var width = WfcLayout.Width * WfcLayout.CellSize;
            var depth = WfcLayout.Height * WfcLayout.CellSize;
            var span = radius > 0.01f ? radius : 1f;
            for (var i = 0; i < RayCount; i++)
                rayBytes[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(rayDistances[i] / span * 255f), 0, 255);

            rayTexture.SetPixelData(rayBytes, 0);
            rayTexture.Apply(false, false);
            memoryTexture.SetPixelData(memory, 0);
            memoryTexture.Apply(false, false);
            Shader.SetGlobalTexture("_SightRays", rayTexture);
            Shader.SetGlobalTexture("_SightMemTex", memoryTexture);
            Shader.SetGlobalVector("_SightOrigin", new Vector4(origin.x, origin.z, radius, 0f));
            Shader.SetGlobalVector("_SightMemRect", new Vector4(0f, 0f, width, depth));
        }
    }
}
