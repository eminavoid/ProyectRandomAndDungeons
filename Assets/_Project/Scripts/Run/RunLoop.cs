using System;
using System.Collections;
using Dungeon.Combat;
using Dungeon.Generation;
using Dungeon.Turns;
using Dungeon.View;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dungeon.Run
{
    public enum RunState
    {
        Running,
        Won,
        Lost
    }

    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(DungeonGenerator))]
    [RequireComponent(typeof(HallEncounter))]
    public sealed class RunLoop : MonoBehaviour
    {
        private HallEncounter encounter;
        private DungeonGenerator generator;
        private SightMemory sight;
        private TurnMovement movement;
        private RunHud hud;
        private Combatant walker;
        private Combatant occupant;
        private int seed;
        private int nextRoll;
        private bool resolving;
        private bool attackSpent;

        public RunState State { get; private set; } = RunState.Running;
        public bool AcceptsPlayerInput => State == RunState.Running && !resolving;
        public Combatant Walker => walker;
        public Combatant Occupant => occupant;
        public string GoalText => hud != null ? hud.GoalText : "";
        public bool BannerVisible => hud != null && hud.BannerVisible;
        public string BannerText => hud != null ? hud.BannerText : "";

        public event Action<RunState> StateChanged;

        private void Awake()
        {
            generator = GetComponent<DungeonGenerator>();
            sight = GetComponent<SightMemory>();
            encounter = GetComponent<HallEncounter>();
            if (generator == null || encounter == null || encounter.Walker == null || encounter.Occupant == null)
            {
                Debug.LogError("La partida no tiene caminante y ocupante.");
                return;
            }

            walker = encounter.Walker;
            occupant = encounter.Occupant;
            seed = generator.Seed;
            movement = generator.Walker.GetComponent<TurnMovement>();
            if (movement == null)
            {
                Debug.LogError("El caminante no tiene turno de movimiento.");
                return;
            }

            movement.Bind(this);
            hud = gameObject.AddComponent<RunHud>();
            hud.Build(this);
        }

        public bool TryPlayerAttack(Combatant target)
        {
            if (!AcceptsPlayerInput || attackSpent)
                return false;
            if (target == null || target == walker || walker == null || walker.Defeated || target.Defeated)
                return false;
            if (sight != null && !sight.IsVisible(target.transform.position))
                return false;
            if (!walker.InReachOf(target.transform))
                return false;

            attackSpent = true;
            Strike(walker, target);
            return true;
        }

        public void AttackOccupant()
        {
            TryPlayerAttack(occupant);
        }

        public void OnPlayerEndedTurn()
        {
            if (State != RunState.Running || resolving)
                return;

            StartCoroutine(EnemyTurn());
        }

        public void Win()
        {
            if (State != RunState.Running)
                return;

            Finish(RunState.Won);
        }

        public void Lose()
        {
            if (State != RunState.Running)
                return;

            Finish(RunState.Lost);
        }

        public void Restart()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
                SceneManager.LoadScene(scene.buildIndex);
            else
                SceneManager.LoadScene(scene.name);
        }

        private IEnumerator EnemyTurn()
        {
            resolving = true;
            movement.SetInputLocked(true);

            if (State == RunState.Running && occupant != null && !occupant.Defeated && walker != null)
            {
                var step = occupant.GetComponent<NavStep>();
                var sense = occupant.Profile != null ? occupant.Profile.SenseMeters : 0f;
                if (SightQuery.Reaches(occupant.transform.position, walker.transform.position, sense))
                {
                    if (!occupant.InReachOf(walker.transform) && step != null)
                    {
                        var goal = StopAtReach(occupant.transform.position, walker.transform.position, occupant.ReachMeters);
                        if (FlatDistance(occupant.transform.position, goal) > 0.2f)
                            yield return StartCoroutine(step.MoveToward(goal, movement.MetersPerTurn));
                    }

                    if (State == RunState.Running && !occupant.Defeated && !walker.Defeated
                        && occupant.InReachOf(walker.transform)
                        && SightQuery.Reaches(occupant.transform.position, walker.transform.position, sense))
                        Strike(occupant, walker);
                }
                else if (step != null && generator != null)
                {
                    var post = generator.HallPost;
                    post.y = occupant.transform.position.y;
                    if (FlatDistance(occupant.transform.position, post) > 0.35f)
                        yield return StartCoroutine(step.MoveToward(post, movement.MetersPerTurn));
                }
            }

            if (State == RunState.Running)
            {
                attackSpent = false;
                movement.Refill();
                movement.SetInputLocked(false);
            }

            resolving = false;
        }

        private Vector3 StopAtReach(Vector3 from, Vector3 target, float reach)
        {
            var flat = new Vector3(target.x - from.x, 0f, target.z - from.z);
            var distance = flat.magnitude;
            Vector3 goal;
            if (distance <= reach || distance < 0.01f)
                goal = from;
            else
            {
                var direction = flat / distance;
                var inside = Mathf.Max(0.35f, reach - 0.45f);
                goal = new Vector3(target.x - direction.x * inside, from.y, target.z - direction.z * inside);
            }

            if (generator != null)
                goal = generator.ClampToHall(goal);
            goal.y = from.y;
            return goal;
        }

        private static float FlatDistance(Vector3 from, Vector3 to)
        {
            var flat = from - to;
            flat.y = 0f;
            return flat.magnitude;
        }

        private void Strike(Combatant attacker, Combatant defender)
        {
            var profile = attacker.Profile;
            var result = AttackRoll.Resolve(
                seed,
                nextRoll,
                profile.AttackBonus,
                defender.Profile.ArmorClass,
                profile.DamageSides,
                profile.DamageBonus);
            nextRoll++;
            if (result.Hit)
                defender.TakeDamage(result.Damage);
            if (!defender.Defeated)
                return;

            if (defender == walker)
                Lose();
            else
                Win();
        }

        private void Finish(RunState next)
        {
            State = next;
            attackSpent = true;
            if (movement != null)
                movement.SetInputLocked(true);
            StopAgent(occupant);
            StateChanged?.Invoke(State);
        }

        private static void StopAgent(Combatant combatant)
        {
            if (combatant == null)
                return;

            var agent = combatant.GetComponent<NavMeshAgent>();
            if (agent == null || !agent.enabled)
                return;

            agent.ResetPath();
            agent.velocity = Vector3.zero;
            agent.isStopped = true;
        }
    }
}
