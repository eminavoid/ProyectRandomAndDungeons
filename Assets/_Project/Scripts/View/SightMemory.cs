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

        private Transform eyes;
        private float[] rayDistances = System.Array.Empty<float>();
        private ushort[] rayWords = System.Array.Empty<ushort>();
        private byte[] lightBytes = System.Array.Empty<byte>();
        private byte[] memory = System.Array.Empty<byte>();
        private readonly Vector4[] lightData = new Vector4[4];
        private Texture2D rayTexture;
        private Texture2D lightTexture;
        private Texture2D memoryTexture;
        private Vector3 origin;
        private float radius = Vision.Horizon;
        private float darkvision;
        private int columns;
        private int rows;

        public void Bind(Transform walker)
        {
            eyes = walker;
            EnsureMap();
        }

        public bool IsVisible(Vector3 world)
        {
            return GlanceAt(world).Visible;
        }

        public Glance GlanceAt(Vector3 world)
        {
            var from = eyes != null ? eyes.position : origin;
            return Vision.GlanceAt(from, world, Darkvision());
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
            if (lightTexture != null)
                Destroy(lightTexture);
            if (memoryTexture != null)
                Destroy(memoryTexture);
        }

        private void Refresh()
        {
            if (eyes == null)
                return;

            EnsureMap();
            origin = eyes.position;
            darkvision = Darkvision();
            radius = Vision.Horizon;
            Vision.Refresh();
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
            StampReach(origin, darkvision);
            foreach (var source in LightSource.All)
                StampReach(source.transform.position, source.DimMeters);
        }

        private void StampReach(Vector3 center, float reach)
        {
            if (reach <= 0f)
                return;

            var minX = Mathf.Max(0, Mathf.FloorToInt((center.x - reach) / MemoryCell));
            var maxX = Mathf.Min(columns - 1, Mathf.FloorToInt((center.x + reach) / MemoryCell));
            var minZ = Mathf.Max(0, Mathf.FloorToInt((center.z - reach) / MemoryCell));
            var maxZ = Mathf.Min(rows - 1, Mathf.FloorToInt((center.z + reach) / MemoryCell));
            var slop = MemoryCell * 0.5f;
            for (var iz = minZ; iz <= maxZ; iz++)
            {
                for (var ix = minX; ix <= maxX; ix++)
                {
                    var cell = new Vector3((ix + 0.5f) * MemoryCell, origin.y, (iz + 0.5f) * MemoryCell);
                    if (!Inside(cell, slop))
                        continue;

                    var fromViewer = new Vector2(cell.x - origin.x, cell.z - origin.z).magnitude;
                    if (Vision.Illumination(cell) == LightBand.Dark && fromViewer > darkvision)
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

        private float Darkvision()
        {
            var combatant = eyes != null ? eyes.GetComponent<Combatant>() : null;
            if (combatant != null && combatant.Profile != null)
                return combatant.Profile.DarkvisionMeters;

            return 0f;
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
            if (memoryTexture != null && rayTexture != null && lightTexture != null
                && nextColumns == columns && nextRows == rows
                && rayDistances.Length == RayCount && rayWords.Length == RayCount
                && lightBytes.Length == RayCount * 4
                && memory.Length == columns * rows)
                return;

            columns = nextColumns;
            rows = nextRows;
            rayDistances = new float[RayCount];
            rayWords = new ushort[RayCount];
            lightBytes = new byte[RayCount * 4];
            memory = new byte[columns * rows];
            if (rayTexture != null)
                Destroy(rayTexture);
            if (lightTexture != null)
                Destroy(lightTexture);
            if (memoryTexture != null)
                Destroy(memoryTexture);

            rayTexture = new Texture2D(RayCount, 1, GraphicsFormat.R16_UNorm, TextureCreationFlags.None)
            {
                name = "SightRays",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            lightTexture = new Texture2D(RayCount, 4, GraphicsFormat.R8_UNorm, TextureCreationFlags.None)
            {
                name = "LightRays",
                filterMode = FilterMode.Point,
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
                rayWords[i] = (ushort)Mathf.Clamp(Mathf.RoundToInt(rayDistances[i] / span * 65535f), 0, 65535);

            var count = 0;
            foreach (var source in LightSource.All)
            {
                if (count >= 4)
                    break;

                var position = source.transform.position;
                lightData[count] = new Vector4(position.x, position.z, source.BrightMeters, source.DimMeters);
                source.WriteRays(lightBytes, count);
                count++;
            }

            for (var i = count; i < 4; i++)
            {
                lightData[i] = Vector4.zero;
                var offset = i * RayCount;
                for (var ray = 0; ray < RayCount; ray++)
                    lightBytes[offset + ray] = 0;
            }

            rayTexture.SetPixelData(rayWords, 0);
            rayTexture.Apply(false, false);
            lightTexture.SetPixelData(lightBytes, 0);
            lightTexture.Apply(false, false);
            memoryTexture.SetPixelData(memory, 0);
            memoryTexture.Apply(false, false);
            Shader.SetGlobalTexture("_SightRays", rayTexture);
            Shader.SetGlobalTexture("_LightRays", lightTexture);
            Shader.SetGlobalTexture("_SightMemTex", memoryTexture);
            Shader.SetGlobalFloat("_LightCount", count);
            Shader.SetGlobalVector("_Light0", lightData[0]);
            Shader.SetGlobalVector("_Light1", lightData[1]);
            Shader.SetGlobalVector("_Light2", lightData[2]);
            Shader.SetGlobalVector("_Light3", lightData[3]);
            Shader.SetGlobalVector("_SightOrigin", new Vector4(origin.x, origin.z, radius, darkvision));
            Shader.SetGlobalVector("_SightMemRect", new Vector4(0f, 0f, width, depth));
        }
    }
}
