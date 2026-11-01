using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sağ üstteki plakada "Bölüm 2 · Düşman: 5" (kaçıncı bölümde olunduğu; toplam bölüm sayısı yazılmaz) (hepsi ölünce "Çıkış açık"), boss odasında "Boss"; run bitince "Zindan tamamlandı!" yazar.
    /// </summary>
    public class RunHud : MonoBehaviour
    {
        public static string CompletedText => Core.Localization.Loc.Get("hud.completed");
        public static string BossText => Core.Localization.Loc.Get("hud.boss");

        [SerializeField] private DungeonRun run;
        [SerializeField] private Text label;

        public string Text => label != null ? label.text : string.Empty;

        public static string ExitOpenText => Core.Localization.Loc.Get("hud.exit_open");

        public static string FormatRoom(int roomIndex) => Core.Localization.Loc.Format("runend.room", roomIndex + 1);

        public static string FormatRoom(int roomIndex, int enemiesRemaining) =>
            FormatRoom(roomIndex) + " · " +
            (enemiesRemaining > 0 ? Core.Localization.Loc.Format("hud.enemies_left", enemiesRemaining) : ExitOpenText);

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
                label.text = FormatRoom(roomIndex, run.EnemiesRemaining);
        }

        private void ShowEnemies(int remaining)
        {
            if (label != null && run.Progress != null && !run.IsInBossRoom && !run.IsRunOver)
                label.text = FormatRoom(run.Progress.RoomIndex, remaining);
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
