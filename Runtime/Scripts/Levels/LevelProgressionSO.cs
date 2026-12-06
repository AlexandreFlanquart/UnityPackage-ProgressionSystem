using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Describes every level of the game: XP needed and rewards. Level 1 is the starting level (0 XP).
    /// </summary>
    [CreateAssetMenu(fileName = "LevelProgressionSO", menuName = "ScriptableObjects/Progression/LevelProgressionSO")]
    public class LevelProgressionSO : ScriptableObject
    {
        [Serializable]
        public class LevelDefinition
        {
            [Tooltip("XP needed to reach this level from the previous one. Ignored for level 1.")]
            [SerializeField, Min(1)] private int xpRequired = 100;
            [Tooltip("Shown when this level is reached (what it unlocks...). A term when a translator is set. Empty = nothing.")]
            [SerializeField] private string message;
            [Tooltip("Rewards of this level.")]
            [SerializeField] private List<RewardSO> rewards = new List<RewardSO>();

            public int XpRequired => xpRequired;
            public string Message => message;
            public IReadOnlyList<RewardSO> Rewards => rewards;

            internal void SetXpRequired(int value) => xpRequired = Mathf.Max(1, value);
        }

        [Header("XP formula (used by the 'Fill XP from formula' context menu)")]
        [Tooltip("XP needed to reach level 2.")]
        [SerializeField, Min(1)] private int baseXp = 100;
        [Tooltip("Each level needs growth x the XP of the previous one.")]
        [SerializeField, Min(1f)] private float growth = 1.2f;

        [Header("Levels (element 0 = level 1)")]
        [Tooltip("Every level of the game, in order. Their count is the max level.")]
        [SerializeField] private List<LevelDefinition> levels = new List<LevelDefinition>();

        public int MaxLevel => levels.Count;

        /// <summary>Rewards of a level (1-based). Empty if the level does not exist.</summary>
        public IReadOnlyList<RewardSO> GetRewards(int level)
        {
            if (level < 1 || level > levels.Count)
                return Array.Empty<RewardSO>();
            return levels[level - 1].Rewards;
        }

        /// <summary>Message of a level (1-based). Null if the level does not exist.</summary>
        public string GetMessage(int level) => level >= 1 && level <= levels.Count ? levels[level - 1].Message : null;

        /// <summary>XP needed to go from level n to level n+1, at index n-1.</summary>
        public int[] BuildXpTable()
        {
            int count = Mathf.Max(0, levels.Count - 1);
            var table = new int[count];
            for (int i = 0; i < count; i++)
                table[i] = levels[i + 1].XpRequired;
            return table;
        }

        [ContextMenu("Fill XP from formula")]
        private void FillXpFromFormula()
        {
            for (int i = 1; i < levels.Count; i++)
                levels[i].SetXpRequired(Mathf.RoundToInt(baseXp * Mathf.Pow(growth, i - 1)));
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
