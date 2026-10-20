using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sağ üstteki plakada "Bölüm 2/8 · Düşman: 5" (hepsi ölünce "Çıkış açık"), boss odasında "Boss"; run bitince "Zindan tamamlandı!" yazar.
    /// </summary>
    public class RunHud : MonoBehaviour
    {
        public const string CompletedText = "Zindan tamamlandı!";
        public const string BossText = "Boss";

        [SerializeField] private DungeonRun run;
        [SerializeField] private Text label;

        public string Text => label != null ? label.text : string.Empty;

        public const string ExitOpenText = "Çıkış açık";

        public static string FormatRoom(int roomIndex, int totalRooms) => $"Bölüm {roomIndex + 1}/{totalRooms}";

        public static string FormatRoom(int roomIndex, int totalRooms, int enemiesRemaining) =>
            FormatRoom(roomIndex, totalRooms) + " · " + (enemiesRemaining > 0 ? $"Düşman: {enemiesRemaining}" : ExitOpenText);

        public void Bind(DungeonRun dungeonRun, Text text)
        {
            if (isActiveAndEnabled)
                Unsubscribe();

            run = dungeonRun;
            label = text;

            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (run == null)
                return;

            run.RoomStarted += ShowRoom;
            run.RunCompleted += ShowCompleted;
            run.BossRoomStarted += ShowBoss;
            run.EnemiesRemainingChanged += ShowEnemies;
            if (run.IsInBossRoom)
                ShowBoss();
            else if (run.Progress != null)
                ShowRoom(run.Progress.RoomIndex, run.Progress.TotalRooms);
        }

        private void Unsubscribe()
        {
            if (run == null)
                return;

            run.RoomStarted -= ShowRoom;
            run.RunCompleted -= ShowCompleted;
            run.BossRoomStarted -= ShowBoss;
            run.EnemiesRemainingChanged -= ShowEnemies;
        }

        private void ShowRoom(int roomIndex, int totalRooms)
        {
            if (label != null)
                label.text = FormatRoom(roomIndex, totalRooms, run.EnemiesRemaining);
        }

        private void ShowEnemies(int remaining)
        {
            if (label != null && run.Progress != null && !run.IsInBossRoom && !run.IsRunOver)
                label.text = FormatRoom(run.Progress.RoomIndex, run.Progress.TotalRooms, remaining);
        }

        private void ShowBoss()
        {
            if (label != null)
                label.text = BossText;
        }

        private void ShowCompleted()
        {
            if (label != null)
                label.text = CompletedText;
        }
    }
}
