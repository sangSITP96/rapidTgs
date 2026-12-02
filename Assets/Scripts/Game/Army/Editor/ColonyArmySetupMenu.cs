using Game.Army;
using Game.Army.DebugTools;
using Game.Persistence;
using Game.Recruitment;
using Game.Troops;
using UnityEditor;
using UnityEngine;

namespace Game.Army.EditorTools
{
    public static class ColonyArmySetupMenu
    {
        private const string SettingsFolder = "Assets/Scripts/Game/Army/Config";
        private const string SettingsPath = SettingsFolder + "/BrigadeContractSettings.asset";

        [MenuItem("Tools/Colony Army/Create Brigade Contract Settings")]
        public static void CreateSettings()
        {
            EnsureFolder(SettingsFolder);
            var existing = AssetDatabase.LoadAssetAtPath<BrigadeContractSettings>(SettingsPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                Debug.Log($"[ColonyArmy] Settings already exist at {SettingsPath}");
                return;
            }

            var asset = ScriptableObject.CreateInstance<BrigadeContractSettings>();
            AssetDatabase.CreateAsset(asset, SettingsPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            Debug.Log($"[ColonyArmy] Created {SettingsPath}");
        }

        [MenuItem("Tools/Colony Army/Wire Into Active Scene")]
        public static void WireIntoActiveScene()
        {
            CreateSettings();
            var settings = AssetDatabase.LoadAssetAtPath<BrigadeContractSettings>(SettingsPath);

            CommanderTroopRoster roster = Object.FindFirstObjectByType<CommanderTroopRoster>();
            if (roster == null)
            {
                Debug.LogError("[ColonyArmy] CommanderTroopRoster missing — wire Recruitment/Campaign first.");
                return;
            }

            GameObject host = GameObject.Find("RecruitmentService");
            if (host == null)
            {
                MercenaryHiringService existingHiring = Object.FindFirstObjectByType<MercenaryHiringService>();
                host = existingHiring != null ? existingHiring.gameObject : new GameObject("ColonyArmyService");
                if (existingHiring == null)
                    Undo.RegisterCreatedObjectUndo(host, "ColonyArmyService");
            }

            BrigadeContractPool contractPool = host.GetComponent<BrigadeContractPool>()
                                               ?? Undo.AddComponent<BrigadeContractPool>(host);
            ColonyArmyRegistry armyRegistry = host.GetComponent<ColonyArmyRegistry>()
                                              ?? Undo.AddComponent<ColonyArmyRegistry>(host);
            MercenaryHiringService hiring = host.GetComponent<MercenaryHiringService>()
                                            ?? Undo.AddComponent<MercenaryHiringService>(host);
            CommanderProgressPersistence persistence = host.GetComponent<CommanderProgressPersistence>()
                                                       ?? Object.FindFirstObjectByType<CommanderProgressPersistence>();
            if (persistence == null)
                persistence = Undo.AddComponent<CommanderProgressPersistence>(host);

            ColonyArmyDebugController debug = Object.FindFirstObjectByType<ColonyArmyDebugController>();
            if (debug == null)
            {
                var debugGo = new GameObject("ColonyArmyDebug");
                Undo.RegisterCreatedObjectUndo(debugGo, "ColonyArmyDebug");
                debug = Undo.AddComponent<ColonyArmyDebugController>(debugGo);
            }

            SerializedObject poolSo = new SerializedObject(contractPool);
            poolSo.FindProperty("settings").objectReferenceValue = settings;
            poolSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject hiringSo = new SerializedObject(hiring);
            AssignIfExists(hiringSo, "brigadeContractPool", contractPool);
            AssignIfExists(hiringSo, "armyRegistry", armyRegistry);
            AssignIfExists(hiringSo, "roster", roster);
            AssignIfExists(hiringSo, "persistence", persistence);
            hiringSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject persistenceSo = new SerializedObject(persistence);
            AssignIfExists(persistenceSo, "brigadeContractPool", contractPool);
            AssignIfExists(persistenceSo, "armyRegistry", armyRegistry);
            AssignIfExists(persistenceSo, "roster", roster);
            persistenceSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject debugSo = new SerializedObject(debug);
            AssignIfExists(debugSo, "hiring", hiring);
            AssignIfExists(debugSo, "contractPool", contractPool);
            AssignIfExists(debugSo, "armyRegistry", armyRegistry);
            AssignIfExists(debugSo, "roster", roster);
            AssignIfExists(debugSo, "persistence", persistence);
            debugSo.ApplyModifiedPropertiesWithoutUndo();

            contractPool.EnsureInitialized();
            armyRegistry.EnsureArmies();

            EditorUtility.SetDirty(host);
            EditorUtility.SetDirty(debug.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log(
                "[ColonyArmy] Wired: BrigadeContractPool + ColonyArmyRegistry + Hiring + Debug. " +
                "Play → use left OnGUI panel: Select Contract → Hire → Spawn Four Armies → Inspect.");
        }

        private static void AssignIfExists(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
                prop.objectReferenceValue = value;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
