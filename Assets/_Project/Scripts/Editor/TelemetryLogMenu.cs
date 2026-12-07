using ShardsOfTheRealm.Core.Analytics;
using UnityEditor;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>Editörde analiz olaylarını konsola yazar (SHA-126); Play'e basınca geçerli olur.</summary>
    public static class TelemetryLogMenu
    {
        private const string MenuPath = "Tools/Shards/Analiz/Olayları Konsola Yaz";

        [MenuItem(MenuPath)]
        private static void Toggle() =>
            EditorPrefs.SetBool(Telemetry.EditorLogPrefKey, !EditorPrefs.GetBool(Telemetry.EditorLogPrefKey, false));

        [MenuItem(MenuPath, true)]
        private static bool Validate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(Telemetry.EditorLogPrefKey, false));
            return true;
        }
    }
}
