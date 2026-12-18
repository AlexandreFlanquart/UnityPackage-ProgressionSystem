using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem.Tests
{
    public class ComboTests
    {
        [Test]
        public void Failure_BreaksTheStreak_AndKeepsTheBest()
        {
            var counter = new ComboCounter();
            counter.RegisterSuccess();
            counter.RegisterSuccess();
            counter.RegisterFailure();

            Assert.AreEqual(0, counter.Count);
            Assert.AreEqual(2, counter.Best);
            Assert.AreEqual(1, counter.RegisterSuccess());
        }

        [Test]
        public void Reset_ClearsStreakAndBest()
        {
            var counter = new ComboCounter();
            counter.RegisterSuccess();
            counter.Reset();

            Assert.AreEqual(0, counter.Count);
            Assert.AreEqual(0, counter.Best);
        }

        [Test]
        public void TryGetTier_MatchesTheExactStreakOnly()
        {
            var praise = ScriptableObject.CreateInstance<ComboPraiseSO>();
            var serialized = new SerializedObject(praise);
            SerializedProperty tiers = serialized.FindProperty("tiers");
            tiers.arraySize = 1;
            tiers.GetArrayElementAtIndex(0).FindPropertyRelative("count").intValue = 3;
            tiers.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue = "Super !";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsFalse(praise.TryGetTier(2, out _));
            Assert.IsTrue(praise.TryGetTier(3, out ComboPraiseSO.Tier tier));
            Assert.AreEqual("Super !", tier.Text);
            Assert.IsFalse(praise.TryGetTier(4, out _));

            Object.DestroyImmediate(praise);
        }
    }
}
