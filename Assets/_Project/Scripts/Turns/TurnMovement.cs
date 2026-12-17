using Dungeon.Combat;
using Dungeon.Greybox;
using Dungeon.Run;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Dungeon.Turns
{
    public sealed class TurnMovement : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private float metersPerTurn = 9f;
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float sampleRadius = 1.5f;

        private NavMeshAgent agent;
        private RunLoop run;
        private float remaining;
        private Vector3 lastPosition;
        private bool inputLocked;

        public float RemainingMeters => remaining;
        public float MetersPerTurn => metersPerTurn;
        public float MoveSpeed => moveSpeed;

        public static void ApplyAgent(NavMeshAgent body, float speed)
        {
            body.speed = speed;
            body.angularSpeed = 720f;
            body.acceleration = 24f;
            body.stoppingDistance = 0.15f;
            body.autoBraking = true;
            body.radius = 0.5f;
            body.height = 2f;
            body.baseOffset = 0f;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            ApplyAgent(agent, moveSpeed);
        }

        private void Start()
        {
            remaining = metersPerTurn;
            lastPosition = transform.position;
        }

        private void Update()
        {
            if (Blocked)
                return;

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                EndTurn();

            if (Blocked)
                return;

            SpendMovement();

            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TryPointer(Mouse.current.position.ReadValue());
        }

        public void Bind(RunLoop loop)
        {
            run = loop;
        }

        public void SetInputLocked(bool locked)
        {
            inputLocked = locked;
            if (locked)
                StopMovement();
        }

        public void StopMovement()
        {
            if (agent == null || !agent.enabled)
                return;

            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }

        public void Refill()
        {
            if (agent != null && agent.enabled)
                agent.isStopped = false;
            remaining = metersPerTurn;
            lastPosition = transform.position;
        }

        public void EndTurn()
        {
            if (Blocked)
                return;

            StopMovement();
            if (run != null)
                run.OnPlayerEndedTurn();
            else
                Refill();
        }

        private bool Blocked => inputLocked || (run != null && !run.AcceptsPlayerInput);

        private void SpendMovement()
        {
            var current = transform.position;
            if (agent.hasPath && !agent.isStopped)
            {
                var step = Vector3.Distance(
                    new Vector3(lastPosition.x, 0f, lastPosition.z),
                    new Vector3(current.x, 0f, current.z));
                remaining = Mathf.Max(0f, remaining - step);
                if (remaining <= 0.05f)
                {
                    remaining = 0f;
                    agent.ResetPath();
                    agent.velocity = Vector3.zero;
                }
            }

            lastPosition = current;
        }

        private void TryPointer(Vector2 screen)
        {
            if (view == null)
                return;

            var ray = view.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 200f))
                return;

            if (run != null)
            {
                var combatant = hit.collider.GetComponentInParent<Combatant>();
                if (combatant != null)
                {
                    run.TryPlayerAttack(combatant);
                    return;
                }
            }

            if (remaining <= 0.05f)
                return;

            if (hit.collider.GetComponentInParent<WalkSurface>() == null)
                return;

            if (!NavMesh.SamplePosition(hit.point, out var onMesh, sampleRadius, NavMesh.AllAreas))
                return;

            var path = new NavMeshPath();
            if (!agent.CalculatePath(onMesh.position, path) || path.status != NavMeshPathStatus.PathComplete)
                return;

            agent.isStopped = false;
            agent.SetDestination(onMesh.position);
        }
    }
}
