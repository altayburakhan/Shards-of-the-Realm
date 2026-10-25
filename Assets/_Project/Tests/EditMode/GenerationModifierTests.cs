using System;
using NUnit.Framework;
using ShardsOfTheRealm.Generation;

namespace ShardsOfTheRealm.Tests
{
    public class GenerationModifierTests
    {
        [Test]
        public void EveryParameter_CanBeReadAndWritten()
        {
            foreach (GenerationParameter parameter in Enum.GetValues(typeof(GenerationParameter)))
            {
                var settings = new GenerationSettings();
                GenerationParameters.Set(settings, parameter, 0.5f);

                var expected = GenerationParameters.IsInteger(parameter) ? 0f : 0.5f; // 0.5 tamsayıda 0'a yuvarlanır (banker)
                Assert.AreEqual(expected, GenerationParameters.Get(settings, parameter), 0.0001f, parameter.ToString());
            }
        }

        [Test]
        public void EveryParameter_WritesItsOwnField()
        {
            foreach (GenerationParameter parameter in Enum.GetValues(typeof(GenerationParameter)))
            {
                var settings = new GenerationSettings();
                var before = Snapshot(settings);
                // Hiçbir varsayılana eşit olmayan bir değer.
                GenerationParameters.Set(settings, parameter, 17f);
                var after = Snapshot(settings);

                var changed = 0;
                for (var i = 0; i < before.Length; i++)
                {
                    if (before[i] != after[i])
                        changed++;
                }
                Assert.AreEqual(1, changed, $"{parameter} tam olarak bir alanı değiştirmeli");
            }
        }

        [Test]
        public void IntegerParameters_AreRounded()
        {
            var settings = new GenerationSettings();
            GenerationParameters.Set(settings, GenerationParameter.Width, 62.6f);
            Assert.AreEqual(63, settings.width);
        }

        [Test]
        public void FactoryMethods_SetOperation()
        {
            Assert.AreEqual(ModifierOperation.Add, GenerationModifier.Add(GenerationParameter.RoomCount, 2f).operation);
            Assert.AreEqual(ModifierOperation.Multiply, GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 1.5f).operation);
        }

        [Test]
        public void ToString_IsReadable()
        {
            Assert.AreEqual("RoomCount +2", GenerationModifier.Add(GenerationParameter.RoomCount, 2f).ToString());
            Assert.AreEqual("EnemyDensity ×1.5", GenerationModifier.Multiply(GenerationParameter.EnemyDensity, 1.5f).ToString()
                .Replace(',', '.'));
        }

        private static float[] Snapshot(GenerationSettings settings)
        {
            var values = Enum.GetValues(typeof(GenerationParameter));
            var snapshot = new float[values.Length];
            foreach (GenerationParameter parameter in values)
                snapshot[(int)parameter] = GenerationParameters.Get(settings, parameter);
            return snapshot;
        }
    }
}
