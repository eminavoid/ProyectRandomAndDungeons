using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Dungeon.Combat
{
    public sealed class NavStep : MonoBehaviour
    {
        private NavMeshAgent agent;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        public IEnumerator MoveToward(Vector3 worldTarget, float meters)
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                yield break;

            var path = new NavMeshPath();
            if (!agent.CalculatePath(worldTarget, path) || path.status == NavMeshPathStatus.PathInvalid || path.corners.Length < 2)
                yield break;

            var point = Along(path.corners, meters);
            agent.isStopped = false;
            agent.SetDestination(point);

            var steps = 0;
            var stuck = 0;
            var previous = float.MaxValue;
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

            if (!agent.enabled)
                yield break;

            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        static Vector3 Along(Vector3[] corners, float meters)
        {
            var left = Mathf.Max(0f, meters);
            for (var i = 1; i < corners.Length; i++)
            {
                var from = corners[i - 1];
                var to = corners[i];
                var span = Vector3.Distance(from, to);
                if (left <= span || i == corners.Length - 1)
                {
                    if (span <= 0.0001f)
                        return to;
                    var t = span <= left ? 1f : left / span;
                    return Vector3.Lerp(from, to, t);
                }

                left -= span;
            }

            return corners[corners.Length - 1];
        }
    }
}
