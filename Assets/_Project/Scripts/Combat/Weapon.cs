using UnityEngine;

namespace Dungeon.Combat
{
    [CreateAssetMenu(fileName = "Weapon", menuName = "Dungeon/Weapon")]
    public sealed class Weapon : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private float reachMeters = 1.5f;

        public string DisplayName => displayName;
        public float ReachMeters => reachMeters;

#if UNITY_EDITOR
        public void Configure(string weaponName, float reach)
        {
            displayName = weaponName;
            reachMeters = reach;
        }
#endif
    }
}
