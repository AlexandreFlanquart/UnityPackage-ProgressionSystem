using System;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Praises given when a streak reaches a given length, used by <see cref="ComboPraiseUI"/>.</summary>
    [CreateAssetMenu(fileName = "ComboPraise", menuName = "ScriptableObjects/Progression/ComboPraiseSO")]
    public class ComboPraiseSO : ScriptableObject
    {
        /// <summary>One praise and the streak that earns it.</summary>
        [Serializable]
        public class Tier
        {
            [Tooltip("Successes in a row that trigger this praise (exactly this number).")]
            [SerializeField, Min(1)] private int count = 2;
            [Tooltip("Text shown, or localization term.")]
            [SerializeField] private string text;
            [Tooltip("Colour of the text. Alpha 0 = keep the colour of the label.")]
            [SerializeField] private Color color;
            [Tooltip("Optional sound played with the praise.")]
            [SerializeField] private SoundSO sound;

            public int Count => count;
            public string Text => text;
            public Color Color => color;
            public SoundSO Sound => sound;
        }

        [Tooltip("One entry per praise. A streak with no entry shows nothing.")]
        [SerializeField] private List<Tier> tiers = new List<Tier>();

        /// <summary>Finds the praise earned by a streak of exactly <paramref name="count"/> successes.</summary>
        public bool TryGetTier(int count, out Tier tier)
        {
            tier = tiers.Find(candidate => candidate.Count == count);
            return tier != null;
        }
    }
}
