using System;
using UnityEngine;

namespace Dungeon.Combat
{
    public sealed class Combatant : MonoBehaviour
    {
        [SerializeField] private CreatureProfile profile;
        [SerializeField] private Weapon weapon;

        private int hitPoints;

        public CreatureProfile Profile => profile;
        public Weapon Weapon => weapon;
        public string WeaponName => weapon != null ? weapon.DisplayName : "";
        public float ReachMeters => weapon != null && weapon.ReachMeters > 0f ? weapon.ReachMeters : AttackRoll.ReachMeters;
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
            if (Defeated)
                HideReach();
        }

        public void Equip(Weapon carried, Color rangeColor)
        {
            weapon = carried;
            var marker = GetComponent<ReachMarker>();
            if (marker == null)
                marker = gameObject.AddComponent<ReachMarker>();
            marker.Show(ReachMeters, rangeColor);
        }

        public bool InReachOf(Transform other)
        {
            var offset = transform.position - other.position;
            offset.y = 0f;
            var reach = ReachMeters;
            return offset.sqrMagnitude <= reach * reach;
        }

        private void HideReach()
        {
            var marker = GetComponent<ReachMarker>();
            if (marker != null)
                marker.Hide();
        }
    }
}
