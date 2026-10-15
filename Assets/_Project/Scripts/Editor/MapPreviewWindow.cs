using System.Diagnostics;
using System.Linq;
using ShardsOfTheRealm.Generation;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Tools > Shards > Map Preview: seed ve ayarları değiştirip üretilen haritayı anında görmeyi sağlar.
    /// </summary>
    public class MapPreviewWindow : EditorWindow
    {
        [SerializeField] private long seed = 12345;
        [SerializeField] private GenerationSettings settings = new GenerationSettings();

        private SerializedObject serializedWindow;
        private Texture2D texture;
        private Vector2 scroll;
        private string info = string.Empty;
        private bool isValid = true;

        public MapData CurrentMap { get; private set; }
        public GenerationReport LastReport { get; private set; }

        public ulong Seed
        {
            get => unchecked((ulong)seed);
            set => seed = unchecked((long)value);
        }

        public GenerationSettings Settings => settings;

        [MenuItem("Tools/Shards/Map Preview")]
        public static MapPreviewWindow Open()
        {
            var window = GetWindow<MapPreviewWindow>("Map Preview");
            window.minSize = new Vector2(420f, 360f);
            return window;
        }

        public void Regenerate()
        {
            var watch = Stopwatch.StartNew();
            CurrentMap = MapGenerator.Generate(Seed, settings, null, out var report);
            watch.Stop();
            LastReport = report;

            if (texture != null)
                DestroyImmediate(texture);
            texture = MapPreviewRenderer.Render(CurrentMap);

            var problems = MapValidator.Validate(CurrentMap);
            isValid = problems.Count == 0;
            var walkablePercent = 100f * CurrentMap.CountWalkable() / (CurrentMap.Width * CurrentMap.Height);

            info = $"{CurrentMap.Width}x{CurrentMap.Height}  |  oda: {CurrentMap.Rooms.Count}  |  çıkmaz uç: {CurrentMap.DeadEnds.Count}" +
                   $"  |  yürünebilir: %{walkablePercent:0}\n" +
                   $"deneme: {report.Attempts}{(report.UsedFallback ? " (YEDEK HARİTA)" : "")}  |  süre: {watch.Elapsed.TotalMilliseconds:0.00} ms" +
                   $"  |  parmak izi: {CurrentMap.ComputeHash()}\n" +
                   (isValid ? "Doğrulama: geçerli" : "Doğrulama sorunları: " + string.Join(", ", problems.Select(p => p.ToString())));

            Repaint();
        }

        private void OnEnable()
        {
            serializedWindow = new SerializedObject(this);
            Regenerate();
        }

        private void OnDisable()
        {
            if (texture != null)
                DestroyImmediate(texture);
        }

        private void OnGUI()
        {
            serializedWindow.Update();
            EditorGUI.BeginChangeCheck();

            var seedButtonDelta = 0L;
            var randomSeed = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(serializedWindow.FindProperty(nameof(seed)), new GUIContent("Seed"));
                if (GUILayout.Button("◀", GUILayout.Width(28f)))
                    seedButtonDelta = -1;
                if (GUILayout.Button("▶", GUILayout.Width(28f)))
                    seedButtonDelta = 1;
                randomSeed = GUILayout.Button("Rastgele", GUILayout.Width(72f));
            }

            EditorGUILayout.PropertyField(serializedWindow.FindProperty(nameof(settings)), new GUIContent("Ayarlar"), true);

            var changed = EditorGUI.EndChangeCheck();
            serializedWindow.ApplyModifiedProperties();

            // Butonlar alanı doğrudan değiştirir; SerializedObject güncellemesinden sonra uygulanmalı.
            if (seedButtonDelta != 0)
                seed += seedButtonDelta;
            if (randomSeed)
                seed = Random.Range(int.MinValue, int.MaxValue);

            var regenerate = changed || seedButtonDelta != 0 || randomSeed;
            var play = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                regenerate |= GUILayout.Button("Üret");
                play = GUILayout.Button("Sahnede Oyna ▶");
            }

            if (regenerate)
                Regenerate();
            if (play)
            {
                // Pencere GUI'si çizilirken sahne değiştirmek hata verir; bir sonraki editör karesine bırak.
                var playSeed = Seed;
                var playSettings = settings.Clone();
                EditorApplication.delayCall += () => MapPreviewPlaytest.PlayInDungeon(playSeed, playSettings);
            }

            EditorGUILayout.HelpBox(info, isValid ? MessageType.Info : MessageType.Error);
            DrawLegend();
            DrawMap();
        }

        private static void DrawLegend()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                LegendItem("Duvar", MapPreviewRenderer.WallColor);
                LegendItem("Oda", MapPreviewRenderer.FloorColor);
                LegendItem("Koridor", MapPreviewRenderer.CorridorColor);
                LegendItem("Başlangıç", MapPreviewRenderer.StartColor);
                LegendItem("Çıkış", MapPreviewRenderer.ExitColor);
                LegendItem("Çıkmaz uç", MapPreviewRenderer.DeadEndColor);
                GUILayout.FlexibleSpace();
            }
        }

        private static void LegendItem(string label, Color color)
        {
            var rect = GUILayoutUtility.GetRect(12f, 12f, GUILayout.Width(12f));
            EditorGUI.DrawRect(rect, color);
            GUILayout.Label(label, GUILayout.ExpandWidth(false));
        }

        private void DrawMap()
        {
            if (texture == null)
                return;

            scroll = EditorGUILayout.BeginScrollView(scroll);
            // Pikseller net kalsın diye tamsayı büyütme.
            var available = position.width - 24f;
            var scale = Mathf.Max(1, Mathf.FloorToInt(available / texture.width));
            var rect = GUILayoutUtility.GetRect(texture.width * scale, texture.height * scale,
                GUILayout.ExpandWidth(false), GUILayout.ExpandHeight(false));
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, false);
            EditorGUILayout.EndScrollView();
        }
    }
}
