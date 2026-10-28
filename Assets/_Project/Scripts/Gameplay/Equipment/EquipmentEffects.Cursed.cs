using ShardsOfTheRealm.Core.Audio;
using ShardsOfTheRealm.Gameplay.Combat;
using UnityEngine;

namespace ShardsOfTheRealm.Gameplay.Equipment
{
    /// <summary>
    /// Lanetli Kılıç (efsane, tieri yok): öldürülen her düşmanın ruhu çalınır, 1 Ruh Laneti birikir (sınırsız). Her lanet
    /// verilen kılıç hasarını 1, alınan hasarı 0.5 artırır (yarımlar birikip tam olunca eklenir). Kılıç çıkarılınca lanet
    /// kalır, yalnız yenisi birikmez. Koşu boyunca sürer (oyuncu bölümler arasında aynı kalır).
    /// </summary>
    public partial class EquipmentEffects
    {
        public const float CurseDamagePerStack = 1f;
        public const float CurseTakenPerStack = 0.5f;

        private float curseDebt;

        /// <summary>Biriken Ruh Laneti.</summary>
        public int CurseStacks { get; private set; }

        /// <summary>Oyuncunun öldürdüğü (kendisi ya da süreli hasarı) düşman: kılıç takılıysa 1 Ruh Laneti.</summary>
        private void CursedOnAnyDamage(Health target, DamageInfo hit, int dealt)
        {
            if (dealt > 0 && target != null && target.IsDead && target.CountsAsKill && target.Faction == Faction.Enemy &&
                hit.Source == gameObject)
                StealSoul();
        }

        /// <summary>Ruh çalınır: Lanetli Kılıç takılıysa 1 lanet birikir.</summary>
        public void StealSoul()
        {
            if (Equipment.Effect(EquipmentEffect.CursedSoulSteal) <= 0f)
                return;
            CurseStacks++;
            SfxPlayer.Play(SfxId.SoulSteal, transform.position);
        }

        private int CursedOutgoing(int damage) =>
            CurseStacks > 0 && damage > 0 ? damage + Mathf.RoundToInt(CurseStacks * CurseDamagePerStack) : damage;

        /// <summary>Alınan hasar lanet başına 0.5 artar; yarımlar birikir, tam olunca eklenir.</summary>
        private int CursedFilter(int amount)
        {
            if (CurseStacks <= 0 || amount <= 0)
                return amount;
            curseDebt += CurseStacks * CurseTakenPerStack;
            var extra = Mathf.FloorToInt(curseDebt);
            curseDebt -= extra;
            return amount + extra;
        }

        /// <summary>Laneti sıfırlar (yeni koşu, Sandbox).</summary>
        public void ClearCurse()
        {
            CurseStacks = 0;
            curseDebt = 0f;
        }
    }
}
