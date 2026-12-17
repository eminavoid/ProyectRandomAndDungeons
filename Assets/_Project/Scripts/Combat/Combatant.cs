using System;
using UnityEngine;

namespace Dungeon.Combat
{
    public sealed class Combatant : MonoBehaviour
    {
        [SerializeField] private CreatureProfile profile;

        private int hitPoints;

        public CreatureProfile Profile => profile;
        public int HitPoints => hitPoints;
        public int MaxHitPoints => profile != null ? profile.MaxHitPoints : 0;
        public bool Defeated => hitPoints <= 0;
        public string DisplayName => profile != null ? profile.DisplayName : name;

        public event Action HitPointsChanged;

        public void Bind(CreatureProfile creatureProfile)
        {
            profile = creatureProfile;
            hitPoints = creatureProfile.MaxHitPoints;
            HitPointsChanged?.Invoke();
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || Defeated)
                return;

            hitPoints = Mathf.Max(0, hitPoints - amount);
            HitPointsChanged?.Invoke();
        }

        public bool InReachOf(Transform other)
        {
            var offset = transform.position - other.position;
            offset.y = 0f;
            var reach = AttackRoll.ReachMeters;
            return offset.sqrMagnitude <= reach * reach;
        }
    }
}
