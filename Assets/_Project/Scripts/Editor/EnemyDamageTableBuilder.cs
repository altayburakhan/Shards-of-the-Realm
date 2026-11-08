using ShardsOfTheRealm.Gameplay.Combat;
using ShardsOfTheRealm.Gameplay.Enemies;
using UnityEditor;
using UnityEngine;

namespace ShardsOfTheRealm.EditorTools
{
    /// <summary>
    /// Resources/EnemyDamageTypes: düşman ve boss türlerinin saldırı tipi, direnç ve zayıflıkları (Dusman_Listesi.txt).
    /// Satır zaten varsa dokunmaz (Unity'deki dengeleme korunur); yalnız eksik türleri ekler.
    /// </summary>
    public static class EnemyDamageTableBuilder
    {
        public const string AssetPath = "Assets/_Project/Resources/" + EnemyDamageTable.ResourceName + ".asset";

        /// <summary>Varsayılan satırlar: (kimlik, saldırı tipi, (tip, direnç)...).</summary>
        public static EnemyDamageTable.Entry[] Defaults() => new[]
        {
            // Yarasa: ısırır (Kan); yankıyla yön bulur, Ses onu sersemletir; uçtuğu için Toprak'a bağışık.
            Row("Bat", DamageType.Blood, (DamageType.Sound, -0.5f), (DamageType.Poison, 0.25f), (DamageType.Earth, 1f)),
            // Goblinler: sağlam midelidir (Zehir), kuru deri giyer (Ateş).
            Row("Goblin", DamageType.Physical, (DamageType.Poison, 0.25f), (DamageType.Fire, -0.25f)),
            Row("GoblinArcher", DamageType.Physical, (DamageType.Poison, 0.25f), (DamageType.Fire, -0.25f)),
            // Bombacı: ateşle yaşar; ıslanınca fitili söner.
            Row("GoblinBomber", DamageType.Fire, (DamageType.Fire, 0.5f), (DamageType.Water, -0.5f)),
            // İskeletler: kanı ve iç organı yok (Kan ve Zehir bağışık; tahta kılıç hep envanterde, fizikselle vurulur); kemikleri
            // titreşimle çatlar (Ses), kaya darbesiyle kırılır (Toprak).
            Row("Skeleton", DamageType.Physical, (DamageType.Blood, 1f), (DamageType.Poison, 1f), (DamageType.Sound, -0.5f),
                (DamageType.Earth, -0.5f)),
            Row("SkeletonArcher", DamageType.Physical, (DamageType.Blood, 1f), (DamageType.Poison, 1f), (DamageType.Sound, -0.5f),
                (DamageType.Earth, -0.5f)),
            Row("GiantSkeleton", DamageType.Physical, (DamageType.Physical, 0.15f), (DamageType.Blood, 1f),
                (DamageType.Poison, 1f), (DamageType.Sound, -0.5f), (DamageType.Earth, -0.5f)),
            // Nekromant: çürütür ve çürümeye alışkındır; alev ona işler.
            Row("Necromancer", DamageType.Rot, (DamageType.Rot, 0.5f), (DamageType.Fire, -0.25f)),
            // Kalkanlı Asker: ağır zırh (Fiziksel), metal zırhı yıldırımı çeker.
            Row("ShieldSoldier", DamageType.Physical, (DamageType.Physical, 0.25f), (DamageType.Lightning, -0.5f)),
            // Balçıklar: zehirli ve sulu; vuruşu ve kayayı yutar (Fiziksel, Toprak), ateşte kurur.
            Row("Slime", DamageType.Poison, (DamageType.Physical, 0.25f), (DamageType.Poison, 0.75f), (DamageType.Water, 0.5f),
                (DamageType.Fire, -0.5f), (DamageType.Earth, 0.5f)),
            Row("SlimeSmall", DamageType.Poison, (DamageType.Physical, 0.25f), (DamageType.Poison, 0.75f), (DamageType.Water, 0.5f),
                (DamageType.Fire, -0.5f), (DamageType.Earth, 0.5f)),
            // Taklitçi: tahta sandık; kanı yok gibi.
            Row("Mimic", DamageType.Physical, (DamageType.Physical, 0.15f), (DamageType.Fire, -0.5f), (DamageType.Blood, 0.5f)),
            // Bosslar (BossDefinition asset adı).
            Row("MadSoldier", DamageType.Physical, (DamageType.Physical, 0.15f), (DamageType.Lightning, -0.25f)),
            Row("Minotaur", DamageType.Physical, (DamageType.Physical, 0.2f), (DamageType.Sound, -0.25f)),
            Row("CursedKnight", DamageType.Physical, (DamageType.Physical, 0.2f), (DamageType.Rot, 0.5f),
                (DamageType.Blood, 0.5f), (DamageType.Lightning, -0.25f)),
        };

        private static EnemyDamageTable.Entry Row(string id, DamageType attack, params (DamageType type, float value)[] values)
        {
            var entry = new EnemyDamageTable.Entry { id = id, attackType = attack };
            foreach (var (type, value) in values)
                entry.SetResistance(type, value);
            return entry;
        }

        public static EnemyDamageTable Build()
        {
            var table = AssetDatabase.LoadAssetAtPath<EnemyDamageTable>(AssetPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<EnemyDamageTable>();
                AssetDatabase.CreateAsset(table, AssetPath);
            }
            foreach (var row in Defaults())
            {
                if (table.Find(row.id) == null)
                    table.entries.Add(row);
            }
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            return table;
        }
    }
}
