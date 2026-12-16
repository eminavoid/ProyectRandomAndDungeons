using Dungeon.Greybox;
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
        private float remaining;
        private Vector3 lastPosition;

        public float RemainingMeters => remaining;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = moveSpeed;
            agent.angularSpeed = 720f;
            agent.acceleration = 24f;
            agent.stoppingDistance = 0.15f;
            agent.autoBraking = true;
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.baseOffset = 1f;
        }

        private void Start()
        {
            remaining = metersPerTurn;
            lastPosition = transform.position;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                EndTurn();

            SpendMovement();

            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            TryMoveTo(Mouse.current.position.ReadValue());
        }

        public void EndTurn()
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            remaining = metersPerTurn;
            lastPosition = transform.position;
        }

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

        private void TryMoveTo(Vector2 screen)
        {
            if (remaining <= 0.05f || view == null)
                return;

            var ray = view.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 200f))
                return;

            if (hit.collider.GetComponentInParent<WalkSurface>() == null)
                return;

            if (!NavMesh.SamplePosition(hit.point, out var onMesh, sampleRadius, NavMesh.AllAreas))
                return;

            var path = new NavMeshPath();
            if (!agent.CalculatePath(onMesh.position, path) || path.status != NavMeshPathStatus.PathComplete)
                return;

            agent.SetDestination(onMesh.position);
        }
    }
}
