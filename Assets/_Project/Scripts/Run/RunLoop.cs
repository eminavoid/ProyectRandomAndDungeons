using System;
using System.Collections;
using Dungeon.Combat;
using Dungeon.Generation;
using Dungeon.Turns;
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
            var generator = GetComponent<DungeonGenerator>();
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

            if (State == RunState.Running && occupant != null && !occupant.Defeated && walker != null && !walker.InReachOf(occupant.transform))
            {
                var step = occupant.GetComponent<NavStep>();
                if (step != null)
                    yield return StartCoroutine(step.MoveToward(walker.transform.position, movement.MetersPerTurn));
            }

            if (State == RunState.Running && occupant != null && !occupant.Defeated && walker != null && walker.InReachOf(occupant.transform))
                Strike(occupant, walker);

            if (State == RunState.Running)
            {
                attackSpent = false;
                movement.Refill();
                movement.SetInputLocked(false);
            }

            resolving = false;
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
