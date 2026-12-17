using UnityEditor;
using UnityEngine;

namespace Dungeon.Combat.Editor
{
    public static class CreatureProfileMenu
    {
        const string Folder = "Assets/_Project/Combat";

        [MenuItem("Dungeon/Create Creature Profiles")]
        public static void CreateProfiles()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project", "Combat");

            Write(Folder + "/Walker.asset", "Caminante", 11, 14, 5, 8, 3, 0.5f, 12f);
            Write(Folder + "/Occupant.asset", "Ocupante", 13, 12, 4, 6, 2, 0.5f, 9f);
            WriteWeapon(Folder + "/Hoja.asset", "Hoja", 1.5f);
            WriteWeapon(Folder + "/Asta.asset", "Asta", 3f);
            AssetDatabase.SaveAssets();
        }

        static void WriteWeapon(string path, string weaponName, float reach)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<Weapon>(path);
            if (weapon == null)
            {
                weapon = ScriptableObject.CreateInstance<Weapon>();
                AssetDatabase.CreateAsset(weapon, path);
            }

            weapon.Configure(weaponName, reach);
            EditorUtility.SetDirty(weapon);
        }

        static void Write(string path, string creatureName, int hitPoints, int armor, int bonus, int sides, int bonusDamage, float bodyRadius, float sense)
        {
            var profile = AssetDatabase.LoadAssetAtPath<CreatureProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CreatureProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            profile.Configure(creatureName, hitPoints, armor, bonus, sides, bonusDamage, bodyRadius, sense);
            EditorUtility.SetDirty(profile);
        }
    }
}
