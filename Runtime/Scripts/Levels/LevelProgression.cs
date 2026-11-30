using System;
using System.Collections.Generic;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Serializable snapshot of a <see cref="LevelProgression"/> (JsonUtility compatible).</summary>
    [Serializable]
    public class ProgressionState
    {
        /// <summary>Bump when the shape changes so that loaders can migrate older saves.</summary>
        public int schemaVersion = 1;
        public int totalXp;
        public int[] claimedLevels = Array.Empty<int>();
    }

    /// <summary>
    /// Pure level/XP logic (no MonoBehaviour, no events). Levels are 1-based.
    /// </summary>
    public class LevelProgression
    {
        private readonly int[] _xpToNext;
        private readonly HashSet<int> _claimed = new HashSet<int>();

        public int Level { get; private set; } = 1;
        public int XpInLevel { get; private set; }
        public int TotalXp { get; private set; }

        public int MaxLevel => _xpToNext.Length + 1;
        public bool IsMaxLevel => Level >= MaxLevel;
        public int XpToNextLevel => IsMaxLevel ? 0 : _xpToNext[Level - 1];
        public float Progress01 => IsMaxLevel ? 1f : (float)XpInLevel / XpToNextLevel;

        /// <param name="xpToNext">XP needed to go from level n to n+1, at index n-1 (values below 1 are raised to 1).</param>
        public LevelProgression(IReadOnlyList<int> xpToNext)
        {
            _xpToNext = new int[xpToNext.Count];
            for (int i = 0; i < _xpToNext.Length; i++)
                _xpToNext[i] = Math.Max(1, xpToNext[i]);
        }

        /// <summary>Adds XP and returns the levels reached, in order. XP beyond the max level is ignored.</summary>
        public List<int> AddXp(int amount)
        {
            var reached = new List<int>();
            if (amount <= 0 || IsMaxLevel)
                return reached;

            while (amount > 0 && !IsMaxLevel)
            {
                int missing = XpToNextLevel - XpInLevel;
                int applied = Math.Min(amount, missing);
                XpInLevel += applied;
                TotalXp += applied;
                amount -= applied;

                if (XpInLevel >= XpToNextLevel)
                {
                    Level++;
                    XpInLevel = 0;
                    reached.Add(Level);
                }
            }

            return reached;
        }

        public bool IsReached(int level) => level >= 1 && level <= Level;
        public bool IsClaimed(int level) => _claimed.Contains(level);

        /// <summary>Marks a reached level as claimed. Returns false if unreached or already claimed.</summary>
        public bool MarkClaimed(int level)
        {
            if (!IsReached(level))
                return false;
            return _claimed.Add(level);
        }

        public ProgressionState GetState()
        {
            var claimed = new int[_claimed.Count];
            _claimed.CopyTo(claimed);
            Array.Sort(claimed);
            return new ProgressionState { totalXp = TotalXp, claimedLevels = claimed };
        }

        public void LoadState(ProgressionState state)
        {
            Level = 1;
            XpInLevel = 0;
            TotalXp = 0;
            _claimed.Clear();
            if (state == null)
                return;

            AddXp(Math.Max(0, state.totalXp));
            if (state.claimedLevels == null)
                return;
            foreach (int level in state.claimedLevels)
                MarkClaimed(level);
        }
    }
}
