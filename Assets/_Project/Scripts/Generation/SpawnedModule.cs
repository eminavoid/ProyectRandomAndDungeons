using UnityEngine;

namespace Dungeon.Generation
{
    public sealed class SpawnedModule : MonoBehaviour
    {
        [SerializeField] private ModuleKind kind;
        [SerializeField] private float clearance;

        public ModuleKind Kind => kind;

        public float Clearance => clearance;

        public void Assign(ModuleKind moduleKind, float moduleClearance)
        {
            kind = moduleKind;
            clearance = moduleClearance;
        }
    }
}
