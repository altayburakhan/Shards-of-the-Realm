using NUnit.Framework;
using ShardsOfTheRealm.Gameplay.Player;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Büyücü görselleri: her elementin simgesi ve (Ateş dışında) mermisi var; boyanan dalgaların kareleri yüklenir.</summary>
    public class MageVfxTests
    {
        [Test]
        public void EveryElement_HasIconAndBolt()
        {
            for (var i = 0; i < ElementRecipes.ElementCount; i++)
            {
                var element = (MagicElement)i;
                Assert.IsNotNull(MageVfx.Icon(element), element + " simgesi");
                Assert.AreEqual(MageVfx.Icon(element), MageCasting.ElementIcon(element));
                // Üçlüler (Simya) kodla çizilen mermiyi kullanır.
                if (element != MagicElement.Fire && !ElementRecipes.IsTriple(element))
                    Assert.IsNotNull(MageVfx.Bolt(element), element + " mermisi");
            }
        }

        [Test]
        public void TintableWaves_Load()
        {
            Assert.Greater(MageVfx.WaveFrames.Length, 1);
            Assert.Greater(MageVfx.SoundFrames.Length, 1);
        }
    }
}
