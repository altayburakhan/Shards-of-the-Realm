using System.Linq;
using ShardsOfTheRealm.Gameplay.Equipment;
using ShardsOfTheRealm.Gameplay.Upgrades;
using ShardsOfTheRealm.UI;
using ShardsOfTheRealm.World;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Test kısayolları (Tools/Shards/Test Araçları). Play'de hangi sınıfla başlanacağı (Sandbox/Dungeon'dan doğrudan
    /// Play). Kasaya altın: Play dışında progress.json'a yazar, Play'de açık
    /// Kamp ekranına ya da run'ın kasasına yazar (ekran hemen güncellenir, sonra üstüne yazılmaz). Run altını,
    /// güvenceye alma, boss odası ve elit yapma Play'de zindanda çalışır. Hile paneli (F1) hangi sahnede olursa olsun
    /// sahneye eklenebilir: yükseltmeler, ekipman, düşman/boss, kırılabilirler, parşömenler, tuzak.
    /// </summary>
    public class TestToolsWindow : EditorWindow
    {
        private const string Root = SandboxSceneBuilder.DefaultRoot;
        private int amount = 1000;
        private int runAmount = 100;

        [MenuItem("Tools/Shards/Test Araçları")]
        public static void Open() => GetWindow<TestToolsWindow>("Test Araçları");

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            DrawClass();
            EditorGUILayout.Space();
            DrawBank();
            EditorGUILayout.Space();
            DrawRun();
            EditorGUILayout.Space();
            DrawCheatPanel();
        }

        // --- Sınıf ---

        private static readonly string[] ClassIds = { Core.PlayerClasses.Warrior, Core.PlayerClasses.Mage };
        private static readonly string[] ClassNames = { "Savaşçı", "Büyücü" };

        /// <summary>Play'e Sandbox/Dungeon'dan doğrudan basınca hangi sınıfla başlanır (ana menüden girince menü seçer).</summary>
        private void DrawClass()
        {
            EditorGUILayout.LabelField("Sınıf", EditorStyles.boldLabel);
            var current = EditorPrefs.GetString(Core.PlayerClasses.EditorPlayClassKey, Core.PlayerClasses.Warrior);
            var index = Mathf.Max(0, System.Array.IndexOf(ClassIds, current));
            var chosen = EditorGUILayout.Popup("Play'de sınıf", index, ClassNames);
            if (chosen != index)
                EditorPrefs.SetString(Core.PlayerClasses.EditorPlayClassKey, ClassIds[chosen]);
            if (!Application.isPlaying)
                return;
            // Play'de: sınıfı hemen değiştir (sahne yeniden yüklenir), büyücü araçları (SHA-43).
            if (GUILayout.Button("Sınıfı şimdi değiştir (sahne yeniden yüklenir)"))
            {
                UI.SandboxCheatPanel.SwitchClass();
                EditorPrefs.SetString(Core.PlayerClasses.EditorPlayClassKey, Core.PlayerClasses.Selected);
            }
            var echo = Object.FindFirstObjectByType<Gameplay.Player.MageEcho>();
            if (echo != null && echo.isActiveAndEnabled)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Yankıyı doldur"))
                    UI.SandboxCheatPanel.FillEcho();
                UI.SandboxCheatPanel.ShowMarks = EditorGUILayout.ToggleLeft("İzleri göster", UI.SandboxCheatPanel.ShowMarks);
                EditorGUILayout.EndHorizontal();
            }
        }

        // --- Kasa ---

        private void DrawBank()
        {
            EditorGUILayout.LabelField("Kasa (kalıcı altın)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Şu an", CurrentBank().ToString());
            EditorGUILayout.BeginHorizontal();
            foreach (var quick in new[] { 100, 1000, 10000 })
            {
                if (GUILayout.Button("+" + quick))
                    AddBank(quick);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            amount = EditorGUILayout.IntField(amount);
            if (GUILayout.Button("Ekle", GUILayout.Width(60f)))
                AddBank(amount);
            if (GUILayout.Button("Çıkar", GUILayout.Width(60f)))
                AddBank(-amount);
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Kasayı sıfırla"))
                AddBank(-CurrentBank());
        }

        private static int CurrentBank()
        {
            if (Application.isPlaying)
            {
                var camp = Object.FindAnyObjectByType<CampScreen>();
                if (camp != null)
                    return camp.Bank;
                var keeper = Object.FindAnyObjectByType<RunGoldKeeper>();
                if (keeper != null)
                    return keeper.Bank;
            }
            return ProgressStore.Load().bank;
        }

        /// <summary>Sahnede kasayı tutan bir ekran varsa onun üzerinden (yoksa dosyaya) yazar.</summary>
        public static void AddBank(int value)
        {
            if (Application.isPlaying)
            {
                var camp = Object.FindAnyObjectByType<CampScreen>();
                if (camp != null)
                {
                    camp.AddBank(value);
                    return;
                }
                var keeper = Object.FindAnyObjectByType<RunGoldKeeper>();
                if (keeper != null)
                {
                    keeper.AddBank(value);
                    return;
                }
            }
            var data = ProgressStore.LoadSettled();
            data.bank = Mathf.Max(0, data.bank + value);
            ProgressStore.Save(data);
        }

        // --- Run ---

        private void DrawRun()
        {
            EditorGUILayout.LabelField("Run (Play'de, zindanda)", EditorStyles.boldLabel);
            var keeper = Application.isPlaying ? Object.FindAnyObjectByType<RunGoldKeeper>() : null;
            var run = Application.isPlaying ? Object.FindAnyObjectByType<DungeonRun>() : null;
            GUI.enabled = keeper != null && keeper.RunActive;
            EditorGUILayout.LabelField("Run altını",
                keeper != null ? $"{keeper.Gold.Secured} güvencede, {keeper.Gold.AtRisk} riskte" : "-");
            EditorGUILayout.BeginHorizontal();
            runAmount = EditorGUILayout.IntField(runAmount);
            if (GUILayout.Button("Run'a ekle", GUILayout.Width(90f)))
                keeper.Gold.Add(runAmount);
            if (GUILayout.Button("Güvenceye al", GUILayout.Width(90f)))
                keeper.SecureAll();
            EditorGUILayout.EndHorizontal();
            GUI.enabled = run != null;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Boss odasına geç"))
                run.SkipToBossRoom();
            if (GUILayout.Button("Düşmanları elit yap") && run.SpawnDirector != null)
                run.SpawnDirector.MakeAllElite();
            EditorGUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        // --- Hile paneli ---

        private void DrawCheatPanel()
        {
            EditorGUILayout.LabelField("Hile paneli (F1)", EditorStyles.boldLabel);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Play'de herhangi bir sahneye Sandbox'taki hile panelini ekler.", MessageType.None);
                return;
            }
            var panel = Object.FindAnyObjectByType<SandboxCheatPanel>();
            if (panel != null)
            {
                if (GUILayout.Button(panel.IsOpen ? "Paneli kapat" : "Paneli aç"))
                    panel.Toggle();
                panel.GodMode = EditorGUILayout.Toggle("Ölümsüzlük", panel.GodMode);
                return;
            }
            var player = Object.FindAnyObjectByType<PlayerUpgrades>();
            GUI.enabled = player != null;
            if (GUILayout.Button(player != null ? "Paneli bu sahneye ekle" : "Sahnede oyuncu yok"))
                AddCheatPanel(player).Toggle();
            GUI.enabled = true;
        }

        /// <summary>
        /// Sandbox'taki paneli Play'de kurar. Kurucular asset yazdığı için kullanılmaz: her şey diskteki
        /// asset'lerden yüklenir (yeni eşya/düşman eklenince burada da çıkar).
        /// </summary>
        public static SandboxCheatPanel AddCheatPanel(PlayerUpgrades player)
        {
            var upgrades = Load<UpgradeDefinition>(DungeonSceneBuilder.UpgradeFolder)
                .OrderBy(u => string.IsNullOrEmpty(u.subclass) ? "" : u.subclass)
                .ThenBy(u => u.displayName)
                .ToArray();
            var equipment = Load<EquipmentDefinition>(Root + "/Data")
                .OrderBy(e => e.slot)
                .ThenBy(e => e.Name)
                .ToArray();
            // Ok gibi mermiler değil, yalnız canı olanlar (bosslar dahil).
            var enemies = Load<GameObject>(Root + "/Prefabs/Enemies")
                .Where(e => e.GetComponent<Gameplay.Combat.Health>() != null)
                .OrderBy(e => e.name)
                .ToArray();
            var props = new[] { "barrel_a", "barrel_b", "pot", "jug" }
                .Select(name => DungeonSceneBuilder.BreakablePrefabPath(Root, name))
                .Append(DungeonSceneBuilder.MimicChestPrefabPath(Root))
                .Append(DungeonSceneBuilder.CursedChestPrefabPath(Root))
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(p => p != null)
                .ToArray();

            var panel = new GameObject("CheatPanel").AddComponent<SandboxCheatPanel>();
            panel.Configure(player, upgrades, equipment, enemies,
                AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.TrapPrefabPath(Root)));
            panel.SetProps(props);
            panel.SetScrolls(AssetDatabase.LoadAssetAtPath<GameObject>(DungeonSceneBuilder.ScrollPickupPrefabPath(Root)),
                DungeonSceneBuilder.LoadAllScrolls().ToArray());
            return panel;
        }

        private static System.Collections.Generic.IEnumerable<T> Load<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets("t:" + (typeof(T) == typeof(GameObject) ? "Prefab" : typeof(T).Name), new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null);
    }
}
