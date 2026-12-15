using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    /// <summary>Telefonda bölüm haritası (SHA-238): küçük, 2 odalı, dalsız; parşömen etkileri sınırlı.</summary>
    public class MobileLayoutTests
    {
        [Test]
        public void Default_IsSmallWithTwoRoomsAndNoBranches()
        {
            var shaped = MobileLayout.Shape(new GenerationSettings());
            Assert.AreEqual(MobileLayout.Width, shaped.width);
            Assert.AreEqual(MobileLayout.Height, shaped.height);
            Assert.AreEqual(2, shaped.roomCount);
            Assert.AreEqual(0, shaped.branchCount);
            Assert.AreEqual(MobileLayout.Wander, shaped.mainPathWander, 1e-4f);
        }

        [Test]
        public void ScrollEffects_ScaleSizeButCapRoomsAndBranches()
        {
            var exploration = new GenerationSettings { width = 91, height = 57, roomCount = 6, branchCount = 5 };
            var shaped = MobileLayout.Shape(exploration);
            Assert.AreEqual(57, shaped.width, "44 × 1,3");
            Assert.AreEqual(39, shaped.height, "30 × 1,3");
            Assert.AreEqual(3, shaped.roomCount, "en fazla +1 oda");
            Assert.AreEqual(1, shaped.branchCount, "en fazla 1 dal");
            Assert.AreEqual(6, exploration.roomCount, "verilen ayar değişmez");
        }

        [Test]
        public void Labyrinth_KeepsBranchesShort()
        {
            var labyrinth = new GenerationSettings { mainPathWander = 0.55f, branchMaxLength = 18, branchCount = 4 };
            var shaped = MobileLayout.Shape(labyrinth);
            Assert.AreEqual(MobileLayout.BranchMaxLength, shaped.branchMaxLength);
            Assert.AreEqual(0.4f, shaped.mainPathWander, 1e-4f, "0,2 + labirentin +0,2'si");
        }
    }
}
