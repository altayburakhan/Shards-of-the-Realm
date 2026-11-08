using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Sınıfın sabit zırh görünüşü (savaşçıda zırh, büyücüde cübbe): gövdenin her karesine yapıştırılan katmanlar (adları gövde karesiyle aynı). Takılan
    /// zırh karakterde görünmez, yalnız değerleri işler (EquipmentSlot.Armor).
    /// </summary>
    public class ClassArmor : ScriptableObject
    {
        public const string WarriorResource = "WarriorArmor";
        /// <summary>Büyücünün cübbesi (Tools/character_pipeline/mage_robe.py, savaşçının zırhlı karelerinden).</summary>
        public const string MageResource = "MageRobe";

        public Sprite[] layers = new Sprite[0];

        /// <summary>Savaşçının katmanları (Resources/WarriorArmor; yoksa null).</summary>
        public static Sprite[] Warrior => Load(WarriorResource);

        /// <summary>Sınıfın katmanları: büyücüde cübbe, diğerlerinde savaşçı zırhı.</summary>
        public static Sprite[] For(string classId) =>
            Core.PlayerClasses.IsMage(classId) ? Load(MageResource) ?? Warrior : Warrior;

        private static Sprite[] Load(string resource)
        {
            var armor = Resources.Load<ClassArmor>(resource);
            return armor != null ? armor.layers : null;
        }
    }
}
