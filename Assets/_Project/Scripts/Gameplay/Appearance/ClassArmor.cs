using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Appearance
{
    /// <summary>
    /// Sınıfın sabit zırh görünüşü: gövdenin her karesine yapıştırılan katmanlar (adları gövde karesiyle aynı). Takılan
    /// zırh karakterde görünmez, yalnız değerleri işler (EquipmentSlot.Armor).
    /// </summary>
    public class ClassArmor : ScriptableObject
    {
        public const string WarriorResource = "WarriorArmor";

        public Sprite[] layers = new Sprite[0];

        /// <summary>Savaşçının katmanları (Resources/WarriorArmor; yoksa null).</summary>
        public static Sprite[] Warrior
        {
            get
            {
                var armor = Resources.Load<ClassArmor>(WarriorResource);
                return armor != null ? armor.layers : null;
            }
        }
    }
}
