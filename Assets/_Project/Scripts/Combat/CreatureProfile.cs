using UnityEngine;

namespace Dungeon.Combat
{
    [CreateAssetMenu(fileName = "CreatureProfile", menuName = "Dungeon/Creature Profile")]
    public sealed class CreatureProfile : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private int maxHitPoints = 1;
        [SerializeField] private int armorClass = 10;
        [SerializeField] private int attackBonus;
        [SerializeField] private int damageSides = 6;
        [SerializeField] private int damageBonus;
        [SerializeField] private float radius = 0.5f;
        [SerializeField] private float senseMeters = 9f;

        public string DisplayName => displayName;
        public int MaxHitPoints => maxHitPoints;
        public int ArmorClass => armorClass;
        public int AttackBonus => attackBonus;
        public int DamageSides => damageSides;
        public int DamageBonus => damageBonus;
        public float Radius => radius;
        public float SenseMeters => senseMeters;
        public float DarkvisionMeters => senseMeters;

#if UNITY_EDITOR
        public void Configure(string creatureName, int hitPoints, int armor, int bonus, int sides, int bonusDamage, float bodyRadius, float sense)
        {
            displayName = creatureName;
            maxHitPoints = hitPoints;
            armorClass = armor;
            attackBonus = bonus;
            damageSides = sides;
            damageBonus = bonusDamage;
            radius = bodyRadius;
            senseMeters = sense;
        }
#endif
    }
}
