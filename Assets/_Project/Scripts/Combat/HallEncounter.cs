using Dungeon.Generation;
using Dungeon.Run;
using Dungeon.Turns;
using Dungeon.View;
using UnityEngine;
using UnityEngine.AI;

namespace Dungeon.Combat
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(DungeonGenerator))]
    public sealed class HallEncounter : MonoBehaviour
    {
        [SerializeField] private CreatureProfile walkerProfile;
        [SerializeField] private CreatureProfile occupantProfile;
        [SerializeField] private Weapon walkerWeapon;
        [SerializeField] private Weapon occupantWeapon;

        private Material accent;
        private GameObject occupantRoot;

        public Combatant Walker { get; private set; }
        public Combatant Occupant { get; private set; }

        private void Awake()
        {
            var generator = GetComponent<DungeonGenerator>();
            if (generator == null || generator.Walker == null)
            {
                Debug.LogError("El encuentro necesita el generador y el caminante.");
                return;
            }

            if (walkerProfile == null || occupantProfile == null)
            {
                Debug.LogError("Faltan los perfiles del caminante o del ocupante.");
                return;
            }

            if (walkerWeapon == null || occupantWeapon == null)
            {
                Debug.LogError("Faltan las armas del caminante o del ocupante.");
                return;
            }

            var walkerObject = generator.Walker.gameObject;
            Walker = walkerObject.GetComponent<Combatant>();
            if (Walker == null)
                Walker = walkerObject.AddComponent<Combatant>();
            Walker.Bind(walkerProfile);
            Walker.Equip(walkerWeapon, new Color(0.92f, 0.62f, 0.32f, 1f));
            var torch = walkerObject.GetComponent<LightSource>();
            if (torch == null)
                torch = walkerObject.AddComponent<LightSource>();
            torch.SetRadii(6f, 12f);

            if (!generator.HasHall)
            {
                Debug.LogError("El plano no tiene salón para el ocupante.");
                return;
            }

            if (occupantProfile.Radius > WfcLayout.Clearance(ModuleKind.Hall))
            {
                Debug.LogError("El ocupante no cabe en el claro del salón.");
                return;
            }

            SpawnLantern(generator);
            SpawnOccupant(generator);
            if (GetComponent<RunLoop>() == null)
                gameObject.AddComponent<RunLoop>();
        }

        private void Start()
        {
            if (occupantRoot == null)
                return;

            var agent = occupantRoot.GetComponent<NavMeshAgent>();
            if (!NavMesh.SamplePosition(occupantRoot.transform.position, out var onMesh, 3f, NavMesh.AllAreas))
            {
                Debug.LogError("El ocupante no encontró piso en el salón.");
                return;
            }

            occupantRoot.transform.position = onMesh.position;
            agent.enabled = true;
            agent.Warp(onMesh.position);
        }

        private void OnDestroy()
        {
            if (accent != null)
                Destroy(accent);
        }

        private void SpawnLantern(DungeonGenerator generator)
        {
            var lantern = new GameObject("Lantern");
            lantern.transform.SetParent(ParentOutsideSurface(generator), false);
            lantern.transform.position = generator.HallCenter;
            var light = lantern.AddComponent<LightSource>();
            light.SetRadii(6f, 12f);
        }

        private void SpawnOccupant(DungeonGenerator generator)
        {
            occupantRoot = new GameObject("Occupant");
            occupantRoot.transform.SetParent(ParentOutsideSurface(generator), false);
            occupantRoot.transform.position = generator.HallCenter;

            var movement = generator.Walker.GetComponent<TurnMovement>();
            var agent = occupantRoot.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            TurnMovement.ApplyAgent(agent, movement != null ? movement.MoveSpeed : 4.5f);
            agent.radius = occupantProfile.Radius;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;

            var body = occupantRoot.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var capsule = occupantRoot.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            capsule.radius = occupantProfile.Radius;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Body";
            visual.transform.SetParent(occupantRoot.transform, false);
            visual.transform.localPosition = new Vector3(0f, 1f, 0f);
            var diameter = occupantProfile.Radius * 2f;
            visual.transform.localScale = new Vector3(diameter, 1f, diameter);
            DestroyImmediate(visual.GetComponent<Collider>());

            var sourceRenderer = generator.Walker.GetComponentInChildren<Renderer>();
            if (sourceRenderer != null)
                accent = new Material(sourceRenderer.sharedMaterial);
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                accent = new Material(shader);
            }
            var color = new Color(0.45f, 0.08f, 0.12f, 1f);
            if (accent.HasProperty("_BaseColor"))
                accent.SetColor("_BaseColor", color);
            accent.color = color;
            visual.GetComponent<Renderer>().sharedMaterial = accent;

            Occupant = occupantRoot.AddComponent<Combatant>();
            Occupant.Bind(occupantProfile);
            Occupant.Equip(occupantWeapon, new Color(0.82f, 0.24f, 0.2f, 1f));
            occupantRoot.AddComponent<NavStep>();
            var memory = generator.GetComponent<SightMemory>();
            if (memory != null)
                occupantRoot.AddComponent<SightConcealment>().Bind(memory);
        }

        private Transform ParentOutsideSurface(DungeonGenerator generator)
        {
            var surface = generator.Surface;
            if (surface == null)
                return transform;

            if (transform == surface.transform || transform.IsChildOf(surface.transform))
                return surface.transform.parent;

            return transform;
        }
    }
}
