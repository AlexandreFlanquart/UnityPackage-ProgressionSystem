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
        private int _levelStartXp;

        public int Level { get; private set; } = 1;
        public int XpInLevel { get; private set; }
        public int TotalXp { get; private set; }

        public int MaxLevel => _xpToNext.Length + 1;
        public bool IsMaxLevel => Level >= MaxLevel;

        /// <summary>
        /// Optional condition a level has to meet on top of its XP (a story event for instance): while it
        /// returns false the player keeps earning XP but stays on the previous level. Call
        /// <see cref="Refresh"/> when the condition may have changed. A level reached is never taken back.
        /// </summary>
        public Func<int, bool> CanReach { get; set; }
        public int XpToNextLevel => GetXpToNextLevel(Level);
        public float Progress01 => IsMaxLevel ? 1f : (float)XpInLevel / XpToNextLevel;

        /// <param name="xpToNext">XP needed to go from level n to n+1, at index n-1 (values below 1 are raised to 1).</param>
        public LevelProgression(IReadOnlyList<int> xpToNext)
        {
            _xpToNext = new int[xpToNext.Count];
            for (int i = 0; i < _xpToNext.Length; i++)
                _xpToNext[i] = Math.Max(1, xpToNext[i]);
        }

        /// <summary>XP needed to go from a level (1-based) to the next one. 0 at the max level.</summary>
        public int GetXpToNextLevel(int level) => level >= MaxLevel ? 0 : _xpToNext[level - 1];

        /// <summary>Adds XP and returns the levels reached, in order. All XP is kept, even past the max level.</summary>
        public List<int> AddXp(int amount)
        {
            if (amount <= 0)
                return new List<int>();

            TotalXp += amount;
            return Refresh();
        }

        /// <summary>Levels up as far as the XP and <see cref="CanReach"/> allow, and returns the levels reached.</summary>
        public List<int> Refresh()
        {
            var reached = new List<int>();
            while (!IsMaxLevel && TotalXp - _levelStartXp >= XpToNextLevel
                   && (CanReach == null || CanReach(Level + 1)))
            {
                _levelStartXp += XpToNextLevel;
                Level++;
                reached.Add(Level);
            }

            // A locked level leaves the gauge full rather than overflowing.
            XpInLevel = IsMaxLevel ? 0 : Math.Min(TotalXp - _levelStartXp, XpToNextLevel);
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
            _levelStartXp = 0;
            _claimed.Clear();
            if (state == null)
                return;

            AddXp(Math.Max(0, state.totalXp));
            if (state.claimedLevels == null)
                return;
            // Kept even when not reached (locked by CanReach for now, or XP table raised since the save): its rewards
            // were granted once, reaching it again must not grant them again.
            foreach (int level in state.claimedLevels)
                _claimed.Add(level);
        }
    }
}
