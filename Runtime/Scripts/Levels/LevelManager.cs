using System;
using System.Collections.Generic;
using MyUnityPackage.Toolkit;
using UnityEngine;

namespace MyUnityPackage.ProgressionSystem
{
    public enum RewardClaimMode
    {
        /// <summary>Level rewards are granted as soon as the level is reached.</summary>
        Auto,
        /// <summary>Level rewards wait for <see cref="LevelManager.Claim"/>.</summary>
        Claim
    }

    /// <summary>
    /// Owns the player level/XP and distributes level rewards. It does not persist anything:
    /// use <see cref="GetState"/> / <see cref="LoadState"/> to save it with your own backend.
    /// Registered in the <see cref="ServiceLocator"/>.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Tooltip("Levels, XP table and rewards.")]
        [SerializeField] private LevelProgressionSO progression;
        [Tooltip("Auto: rewards are given at level up (those of level 1 by LoadState). Claim: the player claims them.")]
        [SerializeField] private RewardClaimMode claimMode = RewardClaimMode.Claim;

        private LevelProgression _model;
        private readonly Queue<int> _xpQueue = new Queue<int>();
        private bool _processingXp;

        /// <summary>Raised after XP changed (xpInLevel, xpToNextLevel).</summary>
        public event Action<int, int> OnXpChanged;
        /// <summary>Raised once per level reached, in order.</summary>
        public event Action<int> OnLevelUp;
        /// <summary>Raised when the rewards of a level have been granted.</summary>
        public event Action<int> OnLevelClaimed;
        /// <summary>Raised with the number of levels waiting to be claimed whenever it may have changed.</summary>
        public event Action<int> OnPendingClaimsChanged;
        /// <summary>Raised when the whole state was replaced (load, reset): UIs must refresh fully.</summary>
        public event Action OnStateLoaded;

        // Created on first use: the ServiceLocator can return this component before its Awake.
        private LevelProgression Model
        {
            get
            {
                if (_model != null)
                    return _model;
                if (progression == null)
                    MUPLogger.Error("LevelManager : no LevelProgressionSO assigned", this);
                _model = new LevelProgression(progression != null ? progression.BuildXpTable() : Array.Empty<int>());
                return _model;
            }
        }

        public RewardClaimMode ClaimMode => claimMode;
        public int Level => Model.Level;
        public int MaxLevel => Model.MaxLevel;
        public int XpInLevel => Model.XpInLevel;
        public int XpToNextLevel => Model.XpToNextLevel;
        public int TotalXp => Model.TotalXp;
        public bool IsMaxLevel => Model.IsMaxLevel;
        public float Progress01 => Model.Progress01;

        private void Awake()
        {
            // The next scene may be loaded before the previous one, and its manager, are unloaded.
            ServiceLocator.AddService<LevelManager>(gameObject, replaceExisting: true);
            MUPLogger.Info($"LevelManager initialized : level {Model.Level}/{Model.MaxLevel}, xp {Model.TotalXp}");
        }

        private void OnDestroy()
        {
            ServiceLocator.RemoveService<LevelManager>(this);
        }

        /// <summary>XP needed to go from a level (1-based) to the next one. 0 at the max level.</summary>
        public int GetXpToNextLevel(int level) => Model.GetXpToNextLevel(level);

        /// <summary>Message of a level (1-based). Null if it has none.</summary>
        public string GetMessage(int level) => progression != null ? progression.GetMessage(level) : null;

        /// <summary>Rewards of a level (1-based).</summary>
        public IReadOnlyList<RewardSO> GetRewards(int level)
        {
            return progression != null ? progression.GetRewards(level) : Array.Empty<RewardSO>();
        }

        /// <summary>Number of reached levels whose rewards are still to be claimed (always 0 in Auto mode).</summary>
        public int PendingClaimCount
        {
            get
            {
                if (claimMode == RewardClaimMode.Auto)
                    return 0;

                int count = 0;
                for (int level = 1; level <= Model.Level; level++)
                {
                    if (IsClaimable(level))
                        count++;
                }
                return count;
            }
        }

        public bool IsClaimed(int level) => Model.IsClaimed(level);

        /// <summary>True if the level is reached, has rewards and they were not claimed yet.</summary>
        public bool IsClaimable(int level)
        {
            return Model.IsReached(level) && !Model.IsClaimed(level) && GetRewards(level).Count > 0;
        }

        /// <summary>
        /// Adds a condition to reach a level on top of its XP (null removes it). Set it before
        /// <see cref="LoadState"/>, and call <see cref="RefreshLevel"/> when the condition may have changed.
        /// </summary>
        public void SetLevelCondition(Func<int, bool> canReach)
        {
            Model.CanReach = canReach;
        }

        /// <summary>Levels up with the XP already earned, once a level condition is met.</summary>
        public void RefreshLevel()
        {
            List<int> reached = Model.Refresh();
            if (reached.Count > 0)
                AnnounceProgress(reached);
        }

        /// <summary>Adds XP. Calls made while XP is being processed (e.g. an XP reward) are queued to keep events ordered.</summary>
        public void AddXp(int amount)
        {
            if (amount <= 0)
                return;

            _xpQueue.Enqueue(amount);
            if (_processingXp)
                return;

            _processingXp = true;
            try
            {
                while (_xpQueue.Count > 0)
                    ApplyXp(_xpQueue.Dequeue());
            }
            finally
            {
                _processingXp = false;
            }
        }

        /// <summary>Grants the rewards of a level. Returns false if nothing to claim.</summary>
        public bool Claim(int level)
        {
            if (!IsClaimable(level))
                return false;

            // Marked first: a reward granting XP must not be able to claim this level again.
            Model.MarkClaimed(level);
            foreach (var reward in GetRewards(level))
            {
                if (reward != null)
                    reward.Grant();
            }

            MUPLogger.Info("LevelManager : level " + level + " claimed");
            OnLevelClaimed?.Invoke(level);
            OnPendingClaimsChanged?.Invoke(PendingClaimCount);
            return true;
        }

        /// <summary>Claims every pending level.</summary>
        public void ClaimAll()
        {
            for (int level = 1; level <= Model.Level; level++)
                Claim(level);
        }

        /// <summary>Switches Auto/Claim at runtime. Going to Auto claims what is pending.</summary>
        public void SetClaimMode(RewardClaimMode mode)
        {
            claimMode = mode;
            if (mode == RewardClaimMode.Auto)
                ClaimAll();
            OnPendingClaimsChanged?.Invoke(PendingClaimCount);
            OnStateLoaded?.Invoke();
        }

        public ProgressionState GetState() => Model.GetState();

        /// <summary>
        /// Replaces the progression (e.g. loaded from a backend; null for a new player). In Auto mode, levels not marked
        /// as claimed in the state are claimed right away, level 1 included; in Claim mode nothing is granted.
        /// </summary>
        public void LoadState(ProgressionState state)
        {
            Model.LoadState(state);
            if (claimMode == RewardClaimMode.Auto)
                ClaimAll();
            OnPendingClaimsChanged?.Invoke(PendingClaimCount);
            OnStateLoaded?.Invoke();
        }

        /// <summary>
        /// Back to level 1 with no XP and nothing claimed. Grants nothing: call <see cref="LoadState"/> next, with the
        /// save of the player or null for a new one.
        /// </summary>
        public void ResetProgress()
        {
            Model.LoadState(null);
            MUPLogger.Info("LevelManager : progression reset");
            OnPendingClaimsChanged?.Invoke(PendingClaimCount);
            OnStateLoaded?.Invoke();
        }

        private void ApplyXp(int amount)
        {
            AnnounceProgress(Model.AddXp(amount));
        }

        private void AnnounceProgress(List<int> reached)
        {
            foreach (int level in reached)
            {
                MUPLogger.Info("LevelManager : level up -> " + level);
                if (claimMode == RewardClaimMode.Auto)
                    Claim(level);
                OnLevelUp?.Invoke(level);
            }

            OnXpChanged?.Invoke(Model.XpInLevel, Model.XpToNextLevel);
            OnPendingClaimsChanged?.Invoke(PendingClaimCount);
        }
    }
}
