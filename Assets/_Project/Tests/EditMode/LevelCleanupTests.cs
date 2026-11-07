using NUnit.Framework;
using ShardsOfTheRealm.World;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>SHA-9: bölüm değişince yerdeki bütün eşyalar silinir (yeni haritada duvar içinde kalmasınlar).</summary>
    public class LevelCleanupTests
    {
        [Test]
        public void Clear_RemovesLoosePickups_EvenIfNotTracked_ButKeepsOtherChildren()
        {
            var go = new GameObject("Spawner");
            try
            {
                var director = go.AddComponent<SpawnDirector>();
                // Envanterden atılan eşya gibi: altına konmuş ama listeye eklenmemiş.
                var loose = new GameObject("DroppedItem", typeof(BoxCollider2D));
                loose.AddComponent<EquipmentPickup>();
                loose.transform.SetParent(go.transform);
                // Sahiplenilen eşya.
                var adopted = new GameObject("Adopted", typeof(BoxCollider2D));
                adopted.AddComponent<EquipmentPickup>();
                director.Adopt(adopted);
                Assert.AreSame(go.transform, adopted.transform.parent);
                // Eşya olmayan başka bir çocuk.
                var other = new GameObject("Other");
                other.transform.SetParent(go.transform);

                director.Clear();
                Assert.IsTrue(loose == null, "Listede olmayan yerdeki eşya da silinir");
                Assert.IsTrue(adopted == null, "Sahiplenilen eşya silinir");
                Assert.IsTrue(other != null, "Eşya olmayan çocuğa dokunulmaz");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
