using ShardsOfTheRealm.Core;
using UnityEditor;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>Editörde telefon arayüzünü (dokunmatik kontroller) açıp kapatır; Play'e basınca geçerli olur.</summary>
    public static class MobilePreviewMenu
    {
        private const string MenuPath = "Tools/Shards/Mobil Önizleme";

        [MenuItem(MenuPath)]
        private static void Toggle() =>
            EditorPrefs.SetBool(PlatformInfo.PreviewPrefKey, !EditorPrefs.GetBool(PlatformInfo.PreviewPrefKey, false));

        [MenuItem(MenuPath, true)]
        private static bool Validate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PlatformInfo.PreviewPrefKey, false));
            return true;
        }
    }
}
