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

            Write(Folder + "/Walker.asset", "Caminante", 11, 14, 5, 8, 3, 0.5f);
            Write(Folder + "/Occupant.asset", "Ocupante", 13, 12, 4, 6, 2, 0.5f);
            AssetDatabase.SaveAssets();
        }

        static void Write(string path, string creatureName, int hitPoints, int armor, int bonus, int sides, int bonusDamage, float bodyRadius)
        {
            var profile = AssetDatabase.LoadAssetAtPath<CreatureProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CreatureProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            profile.Configure(creatureName, hitPoints, armor, bonus, sides, bonusDamage, bodyRadius);
            EditorUtility.SetDirty(profile);
        }
    }
}
