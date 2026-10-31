using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;
using Object = UnityEngine.Object;

namespace ShardsOfTheRealm.Tests
{
    public class ScrollCombinerTests
    {
        private readonly List<ScrollDefinition> created = new List<ScrollDefinition>();
        private ScrollDefinition war, treasure, exploration;

        [SetUp]
        public void SetUp()
        {
            war = Make("war", GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 1.5f),
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 0.9f));
            treasure = Make("treasure", GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 0.75f),
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 1.6f));
            exploration = Make("exploration", GenerationModifier.Add(GenerationParameter.RoomCount, 2f),
                GenerationModifier.Multiply(GenerationParameter.Width, 1.3f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var scroll in created)
                Object.DestroyImmediate(scroll);
            created.Clear();
        }

        private ScrollDefinition Make(string id, params GenerationModifier[] modifiers)
        {
            var scroll = ScrollDefinition.Create(id, id, modifiers);
            created.Add(scroll);
            return scroll;
        }

        private static GenerationSettings Base() => new GenerationSettings { enemyDensity = 4f, chestChance = 0.5f, roomCount = 4, width = 50 };

        [Test]
        public void NoScrolls_ReturnsBaseSettings()
        {
            var result = ScrollCombiner.Combine(Base(), new ScrollDefinition[0]);
            Assert.AreEqual(Base().enemyDensity, result.enemyDensity);
            Assert.AreEqual(Base().roomCount, result.roomCount);
        }

        [Test]
        public void SingleScroll_AppliesItsModifiers()
        {
            var result = ScrollCombiner.Combine(Base(), new[] { war });

            Assert.AreEqual(6f, result.enemyDensity, 0.0001f);
            Assert.AreEqual(0.45f, result.chestChance, 0.0001f);
        }

        [Test]
        public void AddAndMultiply_FollowFormula()
        {
            var both = Make("both", GenerationModifier.Multiply(GenerationParameter.RoomCount, 2f),
                GenerationModifier.Add(GenerationParameter.RoomCount, 1f));

            // (4 + 1) × 2 = 10 — ekleme her zaman çarpmadan önce
            Assert.AreEqual(10, ScrollCombiner.Combine(Base(), new[] { both }).roomCount);
        }

        [Test]
        public void Order_DoesNotMatter()
        {
            var a = ScrollCombiner.Combine(Base(), new[] { war, treasure, exploration });
            var b = ScrollCombiner.Combine(Base(), new[] { exploration, war, treasure });

            Assert.AreEqual(a.enemyDensity, b.enemyDensity, 0.0001f);
            Assert.AreEqual(a.chestChance, b.chestChance, 0.0001f);
            Assert.AreEqual(a.roomCount, b.roomCount);
            Assert.AreEqual(a.width, b.width);
        }

        [Test]
        public void SameScrollTwice_StacksEffect()
        {
            var result = ScrollCombiner.Combine(Base(), new[] { war, war });
            Assert.AreEqual(4f * 1.5f * 1.5f, result.enemyDensity, 0.0001f);
        }

        [Test]
        public void WarAndTreasure_RoughlyCancelOnEnemies()
        {
            var result = ScrollCombiner.Combine(Base(), new[] { war, treasure });
            Assert.AreEqual(4f * 1.5f * 0.75f, result.enemyDensity, 0.0001f);
        }

        [Test]
        public void Result_IsValidated()
        {
            var nonsense = Make("nonsense", GenerationModifier.Add(GenerationParameter.RoomCount, -50f),
                GenerationModifier.Multiply(GenerationParameter.ChestChance, 10f));

            var result = ScrollCombiner.Combine(Base(), new[] { nonsense });

            Assert.AreEqual(0, result.roomCount);
            Assert.AreEqual(1f, result.chestChance);
        }

        [Test]
        public void BaseSettings_AreNotModified()
        {
            var baseSettings = Base();
            ScrollCombiner.Combine(baseSettings, new[] { war, exploration });

            Assert.AreEqual(4f, baseSettings.enemyDensity);
            Assert.AreEqual(50, baseSettings.width);
        }

        [Test]
        public void NullEntries_AreIgnored()
        {
            var result = ScrollCombiner.Combine(Base(), new[] { war, null });
            Assert.AreEqual(6f, result.enemyDensity, 0.0001f);
        }

        private ScrollSynergy GuardedTreasure() =>
            ScrollSynergy.Create("guarded", "Korunan Hazine", new[] { "treasure", "war" }, SynergyFeature.GuardedChests,
                GenerationModifier.Add(GenerationParameter.RoomCount, 1f));

        [Test]
        public void Synergy_AppliesOnlyWhenMatched()
        {
            var synergy = GuardedTreasure();
            var catalog = new[] { synergy };

            var matched = ScrollCombiner.Combine(Base(), new[] { treasure, war }, catalog);
            var unmatched = ScrollCombiner.Combine(Base(), new[] { treasure, treasure }, catalog);

            Assert.AreEqual(Base().roomCount + 1, matched.roomCount);
            Assert.AreEqual(Base().roomCount, unmatched.roomCount);
            Object.DestroyImmediate(synergy);
        }

        [Test]
        public void Synergy_StacksWithScrollsInSameFormula()
        {
            var synergy = GuardedTreasure();
            // Keşif oda +2 ekler, sinerji +1: (4 + 2 + 1) = 7 — sıra ne olursa olsun
            var a = ScrollCombiner.Combine(Base(), new[] { treasure, war, exploration }, new[] { synergy });
            var b = ScrollCombiner.Combine(Base(), new[] { exploration, war, treasure }, new[] { synergy });

            Assert.AreEqual(7, a.roomCount);
            Assert.AreEqual(a.roomCount, b.roomCount);
            Assert.AreEqual(a.width, b.width);
            Object.DestroyImmediate(synergy);
        }

        [Test]
        public void ActiveSynergies_ListsMatchesOnly()
        {
            var guarded = GuardedTreasure();
            var other = ScrollSynergy.Create("other", "Diğer", new[] { "mystery", "war" });

            var active = ScrollCombiner.ActiveSynergies(new[] { war, treasure }, new[] { guarded, other });

            CollectionAssert.AreEqual(new[] { guarded }, active);
            CollectionAssert.IsEmpty(ScrollCombiner.ActiveSynergies(new[] { war, treasure }, null));
            Object.DestroyImmediate(guarded);
            Object.DestroyImmediate(other);
        }

        [Test]
        public void ActiveSynergies_DoNotStack_MostScrollsWins()
        {
            var mystery = ScrollDefinition.Create("mystery", "Gizem");
            var arena = ScrollSynergy.Create("dangerous_mystery", "Tehlikeli Gizem", new[] { "war", "mystery" });
            var ruins = ScrollSynergy.Create("lost_ruins", "Kayıp Harabeler", new[] { "exploration", "mystery" });
            var labyrinth = ScrollSynergy.Create("dangerous_labyrinth", "Tehlikeli Labirent",
                new[] { "war", "exploration", "mystery" });
            try
            {
                var active = ScrollCombiner.ActiveSynergies(new[] { war, mystery, exploration },
                    new[] { arena, ruins, labyrinth });
                CollectionAssert.AreEqual(new[] { labyrinth }, active, "Sadece Gölge Avcı; Lanetli Arena olmaz");
                CollectionAssert.AreEqual(new[] { arena },
                    ScrollCombiner.ActiveSynergies(new[] { war, mystery }, new[] { arena, ruins, labyrinth }));
            }
            finally
            {
                Object.DestroyImmediate(mystery);
                Object.DestroyImmediate(arena);
                Object.DestroyImmediate(ruins);
                Object.DestroyImmediate(labyrinth);
            }
        }

        [Test]
        public void Synergy_DoesNotChangeRecipeId()
        {
            // Tarif kimliği sadece parşömenlerden gelir; sinerji onlardan otomatik çıktığı için ayrıca sayılmaz.
            Assert.AreEqual(ScrollCombiner.RecipeId(new[] { treasure, war }), ScrollCombiner.RecipeId(new[] { war, treasure }));
        }

        [Test]
        public void RecipeId_IsOrderIndependent()
        {
            Assert.AreEqual(ScrollCombiner.RecipeId(new[] { war, treasure }), ScrollCombiner.RecipeId(new[] { treasure, war }));
        }

        [Test]
        public void RecipeId_DependsOnContentAndCount()
        {
            var ids = new HashSet<ulong>
            {
                ScrollCombiner.RecipeId(new[] { treasure }),
                ScrollCombiner.RecipeId(new[] { treasure, treasure }),
                ScrollCombiner.RecipeId(new[] { treasure, war }),
                ScrollCombiner.RecipeId(new[] { war }),
            };
            Assert.AreEqual(4, ids.Count);
        }

        [Test]
        public void RecipeId_NoScrollsIsZero()
        {
            Assert.AreEqual(0UL, ScrollCombiner.RecipeId(new ScrollDefinition[0]));
            Assert.AreEqual(0UL, ScrollCombiner.RecipeId(null));
        }

        [Test]
        public void RecipeId_UsesIdNotDisplayName()
        {
            var renamed = Make("war");
            renamed.displayName = "Tamamen Başka İsim";
            Assert.AreEqual(ScrollCombiner.RecipeId(new[] { war }), ScrollCombiner.RecipeId(new[] { renamed }));
        }

        [Test]
        public void RecipeId_EmptyIdThrows()
        {
            var broken = Make("");
            Assert.Throws<ArgumentException>(() => ScrollCombiner.RecipeId(new[] { broken }));
        }
    }
}
