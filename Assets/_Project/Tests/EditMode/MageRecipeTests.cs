using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;
using UnityEngine;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Tarif yuvaları: çubuktaki dizilim kaydedilir, çubuk bozulmaz; boş çubuk kaydedilmez.</summary>
    public class MageRecipeTests
    {
        private GameObject mage;

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(mage);

        [Test]
        public void SaveRecipe_CopiesBar_AndKeepsIt()
        {
            mage = new GameObject("Mage");
            var caster = mage.AddComponent<MageCasting>();
            Assert.IsFalse(caster.SaveRecipe(0), "Boş çubuk kaydedilmez");
            caster.Queue.Add(MagicElement.Fire);
            caster.Queue.Add(MagicElement.Water);
            caster.Queue.Add(MagicElement.Lightning);
            Assert.IsTrue(caster.SaveRecipe(1));
            CollectionAssert.AreEqual(new[] { MagicElement.Steam, MagicElement.Lightning }, caster.Recipe(1));
            Assert.AreEqual(2, caster.Queue.Count, "Çubuk bozulmaz");
            caster.Queue.Clear();
            Assert.AreEqual(2, caster.Recipe(1).Count, "Tarif çubuktan bağımsız");
            Assert.IsNull(caster.Recipe(0));
        }
    }
}
