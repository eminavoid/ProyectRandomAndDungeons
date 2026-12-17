using Unity.Mathematics;

namespace Dungeon.Combat
{
    public readonly struct AttackResult
    {
        public readonly int D20;
        public readonly int Total;
        public readonly bool Hit;
        public readonly bool Critical;
        public readonly int Damage;

        public AttackResult(int d20, int total, bool hit, bool critical, int damage)
        {
            D20 = d20;
            Total = total;
            Hit = hit;
            Critical = critical;
            Damage = damage;
        }
    }

    public static class AttackRoll
    {
        public const float ReachMeters = 1.5f;

        public static int D20(int seed, int rollIndex)
        {
            var rng = Open(seed, rollIndex);
            return rng.NextInt(1, 21);
        }

        public static AttackResult Resolve(int seed, int rollIndex, int attackBonus, int armorClass, int damageSides, int damageBonus)
        {
            var rng = Open(seed, rollIndex);
            var d20 = rng.NextInt(1, 21);
            var total = d20 + attackBonus;
            var critical = d20 == 20;
            var hit = d20 != 1 && (critical || total >= armorClass);
            var damage = 0;
            if (hit)
            {
                var sides = damageSides < 1 ? 1 : damageSides;
                damage = rng.NextInt(1, sides + 1);
                if (critical)
                    damage += rng.NextInt(1, sides + 1);
                damage += damageBonus;
                if (damage < 0)
                    damage = 0;
            }

            return new AttackResult(d20, total, hit, critical, damage);
        }

        static Random Open(int seed, int rollIndex)
        {
            return new Random(Mix(seed, rollIndex));
        }

        static uint Mix(int seed, int rollIndex)
        {
            var mixed = (uint)seed + (uint)rollIndex * 997u;
            return mixed == 0u ? 1u : mixed;
        }
    }
}
