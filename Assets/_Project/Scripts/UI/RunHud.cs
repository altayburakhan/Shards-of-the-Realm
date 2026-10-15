using ShardsOfTheRealm.World;
using UnityEngine;
using UnityEngine.UI;

namespace ShardsOfTheRealm.UI
{
    /// <summary>
    /// Sağ üstte "Bölüm 2/8"; run bitince "Zindan tamamlandı!" yazar.
    /// </summary>
    public class RunHud : MonoBehaviour
    {
        public const string CompletedText = "Zindan tamamlandı!";

        [SerializeField] private DungeonRun run;
        [SerializeField] private Text label;

        public string Text => label != null ? label.text : string.Empty;

        public static string FormatRoom(int roomIndex, int totalRooms) => $"Bölüm {roomIndex + 1}/{totalRooms}";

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
            if (run.Progress != null)
                ShowRoom(run.Progress.RoomIndex, run.Progress.TotalRooms);
        }

        private void Unsubscribe()
        {
            if (run == null)
                return;

            run.RoomStarted -= ShowRoom;
            run.RunCompleted -= ShowCompleted;
        }

        private void ShowRoom(int roomIndex, int totalRooms)
        {
            if (label != null)
                label.text = FormatRoom(roomIndex, totalRooms);
        }

        private void ShowCompleted()
        {
            if (label != null)
                label.text = CompletedText;
        }
    }
}
