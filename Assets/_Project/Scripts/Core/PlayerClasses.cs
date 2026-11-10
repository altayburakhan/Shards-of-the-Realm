namespace ShardsOfTheRealm.Core
{
    /// <summary>
    /// Sınıf kimlikleri ve menüde seçilen sınıf. Oyun kodu (Gameplay) da okuyabilsin diye Core'da; menü (ClassCatalog)
    /// seçimi buraya yazar. Statiktir: sahne değişse de korunur, oyun açılınca Savaşçı.
    /// </summary>
    public static class PlayerClasses
    {
        public const string Warrior = "warrior";
        public const string Mage = "mage";

        public static string Selected { get; set; } = Warrior;

        public static bool IsMage(string id) => id == Mage;

#if UNITY_EDITOR
        /// <summary>Editörde Play'e doğrudan Sandbox/Dungeon'dan basınca hangi sınıfla başlanacağı (Test Araçları seçer).</summary>
        public const string EditorPlayClassKey = "Shards.TestClass";

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void LoadEditorPlayClass() =>
            Selected = UnityEditor.EditorPrefs.GetString(EditorPlayClassKey, Warrior);
#endif
    }
}
