using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Dungeon.Combat
{
    public sealed class NavStep : MonoBehaviour
    {
        private NavMeshAgent agent;
        private StrideLine stride;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            stride = GetComponent<StrideLine>();
            if (stride == null)
                stride = gameObject.AddComponent<StrideLine>();
        }

        public IEnumerator MoveToward(Vector3 worldTarget, float meters)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                yield break;

            var path = new NavMeshPath();
            if (!agent.CalculatePath(worldTarget, path) || path.status == NavMeshPathStatus.PathInvalid || path.corners.Length < 2)
                yield break;

            var clipped = PathSpan.Clip(path.corners, meters);
            if (clipped.Length < 2)
                yield break;

            var point = clipped[clipped.Length - 1];
            stride.Show(clipped);
            agent.isStopped = false;
            agent.SetDestination(point);

            var steps = 0;
            var stuck = 0;
            var previous = float.MaxValue;
            try
            {
                while (steps < 900 && agent.enabled)
                {
                    var offset = agent.transform.position - point;
                    offset.y = 0f;
                    var distance = offset.magnitude;
                    if (distance <= 0.25f)
                        break;

                    if (distance >= previous - 0.01f)
                        stuck++;
                    else
                        stuck = 0;

                    if (stuck > 30 && steps > 10)
                        break;

                    previous = distance;
                    steps++;
                    yield return null;
                }
            }
            finally
            {
                if (stride != null)
                    stride.Hide();
            }

            if (!agent.enabled)
                yield break;

            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }
    }
}
