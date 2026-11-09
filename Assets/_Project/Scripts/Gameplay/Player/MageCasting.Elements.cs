using ShardsOfTheRealm.Gameplay.Upgrades;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Player
{
    /// <summary>
    /// Elementçi (SHA-37): türetmeyi ve tepkimeleri derinleştiren yükseltmeler. Değerler PlayerStats'tan (kademe):
    /// Geniş Çubuk (çubuk 4-5 yuva, 3: dolu çubukla atış güçlü), Simya (üçlü türetme; türetilmiş ve üçlü elementler
    /// güçlü, 3: üçlü atış Yankı doldurur), Kızıl Kor (Yanık birikir, ölünce sıçrar, Yanık'la ölen patlar), Bataklık Ruhu
    /// (Zehirli izi uzun, zehirli düşman fazla hasar alır, ölünce zehir birikintisi), Fırtına Kalbi (zincir uzun, Yüklü izi
    /// bırakır, her sıçramada güçlenir).
    /// </summary>
    public partial class MageCasting
    {
        private void Update() => SyncBar();

        /// <summary>Çubuğun yuva sayısını ve üçlü türetmeyi yükseltmelere göre ayarlar.</summary>
        public void SyncBar()
        {
            queue.Capacity = ElementQueue.DefaultCapacity + StatInt(PlayerStat.BarCapacity);
            queue.AllowTriples = Stat(PlayerStat.TripleDerive) > 0f;
        }

        /// <summary>Büyünün hasarı: Simya'nın türetilmiş / üçlü bonuslarıyla.</summary>
        public int SpellDamage(ElementSpell spell, float power) =>
            spell.Damage(power, Stat(PlayerStat.DerivedDamageBonus), Stat(PlayerStat.TripleDamageBonus));

        /// <summary>Atış anı: Simya 3'te üçlü element içeren atış Yankı doldurur.</summary>
        private void OnElementalistCast(ElementSpell spell)
        {
            if (Stat(PlayerStat.TripleEcho) <= 0f || !spell.HasTriple)
                return;
            Echo?.Add(MageEcho.PerCombine);
        }
    }
}
