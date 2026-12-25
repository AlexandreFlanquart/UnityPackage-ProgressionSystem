using MyUnityPackage.Toolkit;
using System;
using System.Collections.Generic;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Quest is a class that represents a quest.
    /// It contains the quest id, title, description, current progression, max progression, objectives, is completed and is active.
    /// It also contains the events for the quest progression and completion.
    /// </summary>
    public class Quest
    {
        public readonly string id;
        public readonly string title;
        public readonly string description;
        /// <summary>Optional text (or localization term) shown by <see cref="UI_QuestCompletedPopup"/>, e.g. what to do next.</summary>
        public readonly string completionMessage;
        public int currentProgression { get; private set; }
        public int maxProgression { get; private set; }
        public List<QuestStep> steps { get; private set; }
        public IReadOnlyList<RewardSO> rewards { get; private set; }
        public bool isCompleted => currentProgression >= maxProgression;

        /// <summary>True when the quest is on the given step (0 = first) and not completed.</summary>
        public bool IsOnStep(int stepIndex) => !isCompleted && currentProgression == stepIndex;
        public bool isActive { get; private set; } = false;
        public bool isTracked { get; private set; } = false;

        public event Action OnProgressionChanged;
        public event Action OnStarted;
        public event Action OnCompleted;
        /// <summary>Raised when <see cref="isTracked"/> changes.</summary>
        public event Action OnTrackChanged;


        public Quest(string _id, string _title, string _description, List<QuestStep> _steps, IReadOnlyList<RewardSO> _rewards = null,
            string _completionMessage = null)
        {
            id = _id;
            title = _title;
            description = _description;
            completionMessage = _completionMessage;
            steps = _steps;
            rewards = _rewards ?? System.Array.Empty<RewardSO>();
            maxProgression = _steps.Count;
            foreach (QuestStep step in steps)
            {
                step.OnCompleted += OnProgressChange;
            }
        }

        /// <summary>
        /// Starts (true) or pauses (false) the quest. Idempotent: activating an active quest does nothing,
        /// and a completed quest cannot be reactivated. Pausing stops the objectives of the current step.
        /// </summary>
        public void Active(bool _active)
        {
            if (isCompleted || isActive == _active)
                return;

            MUPLogger.Info("active : " + _active + " on " + id);
            isActive = _active;
            if (!isActive)
                steps[currentProgression].Stop();
            // Raised before the objectives start: one already done may complete the quest at once.
            OnStarted?.Invoke();
            StartCurrentStep();
        }

        /// <summary>Snapshot of the quest (status, current step and its objectives progress).</summary>
        public QuestState GetState()
        {
            var state = new QuestState { id = id, active = isActive, completed = isCompleted, step = currentProgression };
            if (!isCompleted)
            {
                var objectives = steps[currentProgression].objectives;
                state.objectives = new int[objectives.Count];
                for (int i = 0; i < objectives.Count; i++)
                    state.objectives[i] = objectives[i].CurrentProgression;
            }
            return state;
        }

        /// <summary>
        /// Restores a snapshot taken by <see cref="GetState"/>. A completed quest is not completed again: only
        /// <see cref="OnProgressionChanged"/> and <see cref="OnStarted"/> are raised so the UI refreshes. A quest whose
        /// objectives turn out to be done as they start goes on and may complete.
        /// </summary>
        public void LoadState(QuestState state)
        {
            if (state == null)
                return;
            Restore(state);
            Resume();
        }

        /// <summary>First half of <see cref="LoadState"/>: takes the snapshot, without any event nor objective started.</summary>
        internal void Restore(QuestState state)
        {
            StopObjectives();
            ResetSteps();

            currentProgression = state.completed ? maxProgression : Math.Clamp(state.step, 0, maxProgression);
            if (!isCompleted)
                steps[currentProgression].Restore(state.objectives);

            // A completed quest stays active (not locked) in the UI.
            isActive = state.active || isCompleted;
            MUPLogger.Info("Quest : " + id + " state loaded (step " + currentProgression + "/" + maxProgression + ")");
        }

        /// <summary>Second half of <see cref="LoadState"/>: refreshes the UI, then starts the objectives.</summary>
        internal void Resume()
        {
            OnProgressionChanged?.Invoke();
            OnStarted?.Invoke();
            StartCurrentStep();
        }

        /// <summary>Stops the objectives of the current step without any event nor change of state (the quest is discarded).</summary>
        internal void StopObjectives()
        {
            if (isActive && !isCompleted)
                steps[currentProgression].Stop();
        }

        private void StartCurrentStep()
        {
            if (isActive && !isCompleted)
                steps[currentProgression].Start();
        }

        private void ResetSteps()
        {
            foreach (QuestStep step in steps)
                step.Restore(new int[step.objectives.Count]);
        }

        /// <summary>
        /// Back to a never started quest (locked, step 0, untracked). Nothing is granted or announced: only the
        /// progression and state events are raised so the UI refreshes.
        /// </summary>
        public void Reset()
        {
            StopObjectives();
            ResetSteps();
            currentProgression = 0;
            isActive = false;
            Track(false);
            OnProgressionChanged?.Invoke();
            OnStarted?.Invoke();
        }

        private void OnProgressChange()
        {
            if (isCompleted) return;

            MUPLogger.Info("quest : OnProgress");
            // The finished step must release its objectives (they listen to static game events).
            steps[currentProgression].Stop();
            int reached = ++currentProgression;
            MUPLogger.Info("currentProgress : " + currentProgression);
            OnProgressionChanged?.Invoke();
            // A handler restarted or reset the quest: what follows is already done.
            if (currentProgression != reached)
                return;

            if (isCompleted)
            {
                OnCompleted?.Invoke();
                MUPLogger.Info("Quest : " + id + " Completed !");
            }
            else
                StartCurrentStep(); // not if the quest was paused by OnProgressionChanged
        }

        public void Track(bool _track)
        {
            if (isTracked == _track)
                return;
            isTracked = _track;
            MUPLogger.Info("track : " + _track + " on " + id);
            OnTrackChanged?.Invoke();
        }

    }
}