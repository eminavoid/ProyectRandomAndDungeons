using System.Collections.Generic;
using Dungeon.Greybox;
using Dungeon.View;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Dungeon.Generation
{
    [DefaultExecutionOrder(-200)]
    public sealed class DungeonGenerator : MonoBehaviour
    {
        [SerializeField] private int seed = 12345;
        [SerializeField] private NavMeshSurface surface;
        [SerializeField] private Transform walker;
        [SerializeField] private Material smallFloor;
        [SerializeField] private Material passageFloor;
        [SerializeField] private Material hallFloor;
        [SerializeField] private Material wallMaterial;

        private readonly Dictionary<Material, Material> fogMaterials = new Dictionary<Material, Material>();
        private NavMeshAgent agent;
        private Vector3 hallCenter;
        private float hallMinX;
        private float hallMaxX;
        private float hallMinZ;
        private float hallMaxZ;
        private bool hasHall;

        public int Seed => seed;
        public Transform Walker => walker;
        public bool HasHall => hasHall;
        public Vector3 HallCenter => hallCenter;
        public Vector3 HallPost => hallCenter;
        public NavMeshSurface Surface => surface;

        public Vector3 ClampToHall(Vector3 world)
        {
            if (!hasHall)
                return world;

            const float inset = 0.8f;
            return new Vector3(
                Mathf.Clamp(world.x, hallMinX + inset, hallMaxX - inset),
                world.y,
                Mathf.Clamp(world.z, hallMinZ + inset, hallMaxZ - inset));
        }

        private void Awake()
        {
            agent = walker.GetComponent<NavMeshAgent>();
            if (agent != null)
                agent.enabled = false;

            Rebuild();
        }

        public void Rebuild()
        {
            hasHall = false;
            var placements = new List<ModulePlacement>();
            if (!WfcLayout.TryGenerate(seed, placements))
            {
                Debug.LogError("La semilla no produjo un plano que conecte la entrada con el salón.");
                return;
            }

            ClearBlockout();
            var occupied = OccupiedCells(placements);
            Vector3 entrance = default;
            var foundEntrance = false;
            foreach (var placement in placements)
                Spawn(placement, occupied, ref entrance, ref foundEntrance);

            Physics.SyncTransforms();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            if (foundEntrance)
                walker.position = entrance;

            var memory = GetComponent<SightMemory>();
            if (memory == null)
                memory = gameObject.AddComponent<SightMemory>();
            memory.Bind(walker);
        }

        private void Start()
        {
            if (agent == null)
                return;

            agent.enabled = true;
            if (NavMesh.SamplePosition(walker.position + Vector3.up, out var onMesh, 3f, NavMesh.AllAreas))
            {
                walker.position = onMesh.position;
                agent.Warp(onMesh.position);
            }
        }

        private void ClearBlockout()
        {
            for (var i = surface.transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(surface.transform.GetChild(i).gameObject);
        }

        private static HashSet<int> OccupiedCells(List<ModulePlacement> placements)
        {
            var occupied = new HashSet<int>();
            foreach (var placement in placements)
            {
                foreach (var cell in WfcLayout.Footprint(placement.Kind, placement.Rotation))
                    occupied.Add((placement.AnchorZ + cell.y) * WfcLayout.Width + placement.AnchorX + cell.x);
            }

            return occupied;
        }

        private void Spawn(ModulePlacement placement, HashSet<int> occupied, ref Vector3 entrance, ref bool foundEntrance)
        {
            var cells = WfcLayout.Footprint(placement.Kind, placement.Rotation);
            var minX = int.MaxValue;
            var minZ = int.MaxValue;
            var maxX = int.MinValue;
            var maxZ = int.MinValue;
            foreach (var cell in cells)
            {
                var x = placement.AnchorX + cell.x;
                var z = placement.AnchorZ + cell.y;
                minX = Mathf.Min(minX, x);
                minZ = Mathf.Min(minZ, z);
                maxX = Mathf.Max(maxX, x);
                maxZ = Mathf.Max(maxZ, z);
            }

            var sizeX = (maxX - minX + 1) * WfcLayout.CellSize;
            var sizeZ = (maxZ - minZ + 1) * WfcLayout.CellSize;
            var center = new Vector3(
                (minX * WfcLayout.CellSize) + (sizeX * 0.5f),
                -0.1f,
                (minZ * WfcLayout.CellSize) + (sizeZ * 0.5f));
            var floor = Box(
                placement.Kind + "_" + placement.AnchorX + "_" + placement.AnchorZ,
                center,
                new Vector3(sizeX + 0.2f, 0.2f, sizeZ + 0.2f),
                FloorMaterial(placement.Kind),
                true);
            floor.AddComponent<SpawnedModule>().Assign(placement.Kind, WfcLayout.Clearance(placement.Kind));

            if (placement.Kind == ModuleKind.SmallRoom
                && placement.AnchorX == WfcLayout.EntranceX
                && placement.AnchorZ == WfcLayout.EntranceZ)
            {
                entrance = new Vector3(center.x, 0f, center.z);
                foundEntrance = true;
            }

            if (placement.Kind == ModuleKind.Hall)
            {
                hallCenter = new Vector3(center.x, 0f, center.z);
                hallMinX = minX * WfcLayout.CellSize;
                hallMaxX = (maxX + 1) * WfcLayout.CellSize;
                hallMinZ = minZ * WfcLayout.CellSize;
                hallMaxZ = (maxZ + 1) * WfcLayout.CellSize;
                hasHall = true;
            }

            foreach (var cell in cells)
            {
                var x = placement.AnchorX + cell.x;
                var z = placement.AnchorZ + cell.y;
                for (var direction = 0; direction < 4; direction++)
                {
                    if (!ShouldSpawnWall(placement, cell, x, z, direction, occupied))
                        continue;
                    SpawnWall(x, z, direction);
                }
            }
        }

        private static bool ShouldSpawnWall(ModulePlacement placement, Unity.Mathematics.int2 cell, int x, int z, int direction, HashSet<int> occupied)
        {
            var socket = WfcLayout.SocketAt(placement.Kind, placement.Rotation, cell.x, cell.y, direction);
            if (socket != Socket.Wall)
                return false;

            var neighborX = x + (direction == 0 ? 1 : direction == 2 ? -1 : 0);
            var neighborZ = z + (direction == 1 ? 1 : direction == 3 ? -1 : 0);
            var inside = neighborX >= 0 && neighborZ >= 0 && neighborX < WfcLayout.Width && neighborZ < WfcLayout.Height;
            if (!inside || !occupied.Contains(neighborZ * WfcLayout.Width + neighborX))
                return true;
            return direction == 0 || direction == 1;
        }

        private void SpawnWall(int x, int z, int direction)
        {
            var alongX = direction == 1 || direction == 3;
            var edgeX = direction == 0 ? (x + 1) * WfcLayout.CellSize : direction == 2 ? x * WfcLayout.CellSize : (x + 0.5f) * WfcLayout.CellSize;
            var edgeZ = direction == 1 ? (z + 1) * WfcLayout.CellSize : direction == 3 ? z * WfcLayout.CellSize : (z + 0.5f) * WfcLayout.CellSize;
            var root = new GameObject("Wall");
            root.transform.SetParent(surface.transform, false);
            root.transform.localPosition = new Vector3(edgeX, 1.5f, edgeZ);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = alongX
                ? new Vector3(WfcLayout.CellSize, 3f, 0.3f)
                : new Vector3(0.3f, 3f, WfcLayout.CellSize);
            body.GetComponent<Renderer>().enabled = false;

            var sight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sight.name = "Sight";
            sight.transform.SetParent(root.transform, false);
            sight.transform.localScale = alongX
                ? new Vector3(WfcLayout.CellSize, 3f, 0.16f)
                : new Vector3(0.16f, 3f, WfcLayout.CellSize);
            sight.GetComponent<Renderer>().enabled = false;
            sight.AddComponent<BlocksSight>();

            var faceMaterial = FogMaterial(wallMaterial);
            SpawnFace(root.transform, alongX, 0.15f, faceMaterial);
            SpawnFace(root.transform, alongX, -0.15f, faceMaterial);
        }

        private static void SpawnFace(Transform root, bool alongX, float side, Material material)
        {
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Face";
            face.transform.SetParent(root, false);
            DestroyImmediate(face.GetComponent<Collider>());
            face.transform.localScale = new Vector3(WfcLayout.CellSize, 3f, 1f);
            if (alongX)
            {
                face.transform.localPosition = new Vector3(0f, 0f, side);
                face.transform.localRotation = side > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                face.transform.localPosition = new Vector3(side, 0f, 0f);
                face.transform.localRotation = Quaternion.Euler(0f, side > 0f ? 90f : -90f, 0f);
            }

            face.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Material FloorMaterial(ModuleKind kind)
        {
            if (kind == ModuleKind.Hall)
                return hallFloor;
            if (kind == ModuleKind.Passage)
                return passageFloor;
            return smallFloor;
        }

        private GameObject Box(string objectName, Vector3 position, Vector3 scale, Material material, bool walkable)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = objectName;
            box.transform.SetParent(surface.transform, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = FogMaterial(material);
            if (walkable)
                box.AddComponent<WalkSurface>();
            return box;
        }

        private Material FogMaterial(Material source)
        {
            if (source != null && fogMaterials.TryGetValue(source, out var existing) && existing != null)
                return existing;

            var shader = Shader.Find("Dungeon/BlockoutFog");
            if (shader == null)
            {
                Debug.LogError("Falta el shader Dungeon/BlockoutFog.");
                return source;
            }

            var fog = new Material(shader);
            fog.name = (source != null ? source.name : "Blockout") + " Sight";
            var color = Color.gray;
            if (source != null)
                color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            if (fog.HasProperty("_BaseColor"))
                fog.SetColor("_BaseColor", color);
            fog.color = color;
            if (source != null)
                fogMaterials[source] = fog;
            return fog;
        }

        private void OnDestroy()
        {
            foreach (var material in fogMaterials.Values)
            {
                if (material != null)
                    Destroy(material);
            }
        }
    }
}
